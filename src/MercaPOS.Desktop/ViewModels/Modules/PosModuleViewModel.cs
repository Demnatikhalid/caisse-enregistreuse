using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Services;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class PosModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly ICatalogService _catalogService;
    private readonly IPosSaleService _saleService;
    private readonly IStoreSettingsService _settingsService;
    private readonly IPermissionService _permissionService;
    private readonly IPendingCartResumeBuffer _resumeBuffer;
    private readonly IReceiptFormatter _receiptFormatter;

    private StoreSettings _settings = new();
    private Guid? _selectedCategoryId;

    public ObservableCollection<CategoryFilterItem> Categories { get; } = [];
    public ObservableCollection<Product> Products { get; } = [];
    public ObservableCollection<CartLineViewModel> CartItems { get; } = [];

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _currencySymbol = "DH";
    [ObservableProperty] private decimal _globalDiscount;
    [ObservableProperty] private decimal _subtotal;
    [ObservableProperty] private decimal _totalDiscount;
    [ObservableProperty] private decimal _taxAmount;
    [ObservableProperty] private decimal _totalAmount;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isError;
    [ObservableProperty] private bool _isManualEntryOpen;
    [ObservableProperty] private string _manualItemName = string.Empty;
    [ObservableProperty] private decimal _manualItemPrice;
    [ObservableProperty] private Sale? _lastCompletedSale;

    public bool CanApplyDiscount => _permissionService.HasPermission(PermissionCode.PosDiscount);
    public bool CanModifyPrice => _permissionService.HasPermission(PermissionCode.PosModifyPrice);
    public bool CanHoldResume => _permissionService.HasPermission(PermissionCode.PosHoldResume);
    public bool IsVatEnabled => _settings.IsVatEnabled;
    public bool HasCartItems => CartItems.Count > 0;

    public Func<PaymentDialogViewModel, bool>? RequestPaymentDialog { get; set; }
    public Action<Sale, StoreSettings, TicketPaperWidth>? RequestReceiptPreview { get; set; }
    public Action? RequestNavigateToHeldCarts { get; set; }

    public PosModuleViewModel(
        ICatalogService catalogService,
        IPosSaleService saleService,
        IStoreSettingsService settingsService,
        IPermissionService permissionService,
        IPendingCartResumeBuffer resumeBuffer,
        IReceiptFormatter receiptFormatter)
    {
        _catalogService = catalogService;
        _saleService = saleService;
        _settingsService = settingsService;
        _permissionService = permissionService;
        _resumeBuffer = resumeBuffer;
        _receiptFormatter = receiptFormatter;
    }

    public async Task InitializeAsync()
    {
        _settings = await _settingsService.GetSettingsAsync();
        CurrencySymbol = string.IsNullOrWhiteSpace(_settings.CurrencySymbol) ? "DH" : _settings.CurrencySymbol;
        OnPropertyChanged(nameof(IsVatEnabled));
        OnPropertyChanged(nameof(CanApplyDiscount));
        OnPropertyChanged(nameof(CanModifyPrice));
        OnPropertyChanged(nameof(CanHoldResume));

        await LoadCategoriesAsync();
        await LoadProductsAsync();

        var resumed = _resumeBuffer.Consume();
        if (resumed is not null)
        {
            RestoreCartPayload(resumed);
            ShowSuccess("Vente en attente reprise dans le panier.");
        }
    }

    partial void OnSearchQueryChanged(string value) => _ = LoadProductsAsync();
    partial void OnGlobalDiscountChanged(decimal value) => RecalculateTotals();

    private async Task LoadCategoriesAsync()
    {
        var cats = await _catalogService.GetCategoriesAsync(activeOnly: true);
        Categories.Clear();
        Categories.Add(new CategoryFilterItem(null, "Tous", "#142D50", isSelected: _selectedCategoryId is null));
        foreach (var cat in cats)
        {
            Categories.Add(new CategoryFilterItem(cat.Id, cat.Name, cat.ColorHex, isSelected: _selectedCategoryId == cat.Id));
        }
    }

    [RelayCommand]
    private async Task SelectCategoryAsync(CategoryFilterItem? item)
    {
        if (item is null)
        {
            return;
        }

        _selectedCategoryId = item.CategoryId;
        foreach (var cat in Categories)
        {
            cat.IsSelected = cat == item;
        }

        await LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        try
        {
            var list = await _catalogService.SearchProductsAsync(SearchQuery, _selectedCategoryId, activeOnly: true);
            Products.Clear();
            foreach (var p in list)
            {
                Products.Add(p);
            }
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    /// <summary>
    /// Support lecteur code-barres USB clavier : Entrée scanne le code exact et l'ajoute au panier.
    /// </summary>
    [RelayCommand]
    private async Task SubmitScanOrSearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            return;
        }

        var exact = await _catalogService.FindByBarcodeOrReferenceAsync(SearchQuery);
        if (exact is not null)
        {
            AddProductToCart(exact);
            SearchQuery = string.Empty;
            return;
        }

        if (Products.Count == 1)
        {
            AddProductToCart(Products[0]);
            SearchQuery = string.Empty;
            return;
        }

        ShowError($"Aucun produit exact trouvé pour '{SearchQuery}'.");
    }

    [RelayCommand]
    private void AddProductToCart(Product? product)
    {
        if (product is null)
        {
            return;
        }

        if (product.TrackStock && product.StockQuantity <= 0m)
        {
            ShowError($"Rupture de stock pour '{product.Name}'.");
            return;
        }

        var existing = CartItems.FirstOrDefault(c => c.ProductId == product.Id && !c.IsPriceModified);
        if (existing is not null)
        {
            if (product.TrackStock && existing.Quantity + 1m > product.StockQuantity)
            {
                ShowError($"Stock disponible insuffisant pour '{product.Name}' ({product.StockQuantity:0.###} {product.Unit}).");
                return;
            }
            existing.Quantity = PosPriceCalculator.RoundQuantity(existing.Quantity + 1m);
        }
        else
        {
            var newLine = new CartLineViewModel(
                product.Id,
                product.Name,
                product.Barcode,
                product.Category?.Name ?? "Autres",
                product.Category?.DisplayOrder ?? int.MaxValue,
                product.SalePrice,
                1m,
                0m,
                product.VatRate,
                product.Unit,
                false,
                OnCartChanged);
            InsertCartLineSortedByCategory(newLine);
        }

        ShowSuccess($"Ajouté : {product.Name}");
        RecalculateTotals();
    }

    [RelayCommand]
    private void ToggleManualEntry()
    {
        if (!CanModifyPrice)
        {
            ShowError("Permission 'PosModifyPrice' requise pour ajouter un article manuel.");
            return;
        }

        IsManualEntryOpen = !IsManualEntryOpen;
    }

    [RelayCommand]
    private void AddManualItem()
    {
        if (!CanModifyPrice)
        {
            ShowError("Permission 'PosModifyPrice' requise.");
            return;
        }

        if (string.IsNullOrWhiteSpace(ManualItemName) || ManualItemPrice <= 0m)
        {
            ShowError("Saisissez un libellé et un prix positif.");
            return;
        }

        InsertCartLineSortedByCategory(new CartLineViewModel(
            null,
            ManualItemName.Trim(),
            null,
            "Article manuel",
            int.MaxValue,
            ManualItemPrice,
            1m,
            0m,
            _settings.DefaultVatRate,
            "Unité",
            true,
            OnCartChanged));

        ManualItemName = string.Empty;
        ManualItemPrice = 0m;
        IsManualEntryOpen = false;
        RecalculateTotals();
    }

    [RelayCommand]
    private void RemoveCartLine(CartLineViewModel? line)
    {
        if (line is null)
        {
            return;
        }
        CartItems.Remove(line);
        RecalculateTotals();
    }

    [RelayCommand]
    private void ClearCart()
    {
        CartItems.Clear();
        GlobalDiscount = 0m;
        RecalculateTotals();
        ShowSuccess("Panier vidé.");
    }

    [RelayCommand]
    private async Task HoldCartAsync()
    {
        if (CartItems.Count == 0)
        {
            ShowError("Le panier est vide.");
            return;
        }

        try
        {
            var payload = new HeldCartPayload(
                CartItems.Select(c => c.ToInput()).ToList(),
                GlobalDiscount,
                null);

            var held = await _saleService.HoldCartAsync(null, payload);
            CartItems.Clear();
            GlobalDiscount = 0m;
            RecalculateTotals();
            ShowSuccess($"Vente mise en attente : {held.Label}");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    [RelayCommand]
    private void OpenHeldCarts() => RequestNavigateToHeldCarts?.Invoke();

    [RelayCommand]
    private async Task OpenPaymentAsync()
    {
        if (CartItems.Count == 0)
        {
            ShowError("Ajoutez au moins un produit avant d'encaisser.");
            return;
        }

        if (RequestPaymentDialog is null)
        {
            return;
        }

        var dialogVm = new PaymentDialogViewModel(TotalAmount, CurrencySymbol);
        if (!RequestPaymentDialog(dialogVm))
        {
            return;
        }

        var payments = dialogVm.BuildValidatedPayments();
        if (payments is null)
        {
            return;
        }

        try
        {
            var request = new CompleteSaleRequest(
                CartItems.Select(c => c.ToInput()).ToList(),
                GlobalDiscount,
                payments);

            var result = await _saleService.CompleteSaleAsync(request);
            LastCompletedSale = result.Sale;

            CartItems.Clear();
            GlobalDiscount = 0m;
            RecalculateTotals();
            await LoadProductsAsync();

            var msg = $"Vente {result.Sale.TicketNumber} validée ({result.Sale.TotalAmount:0.00} {CurrencySymbol} • Monnaie : {result.Sale.ChangeDue:0.00} {CurrencySymbol}).";
            if (result.LowStockWarnings.Count > 0)
            {
                msg += " ⚠ " + string.Join(" | ", result.LowStockWarnings);
            }
            ShowSuccess(msg);

            if (dialogVm.ShowReceiptAfterSale)
            {
                RequestReceiptPreview?.Invoke(result.Sale, _settings, dialogVm.SelectedPaperWidth);
            }
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    [RelayCommand]
    private void ReprintLastReceipt()
    {
        if (LastCompletedSale is null)
        {
            ShowError("Aucun ticket récent à réimprimer.");
            return;
        }

        RequestReceiptPreview?.Invoke(LastCompletedSale, _settings, TicketPaperWidth.Mm80);
    }

    private void OnCartChanged()
    {
        var zeroLines = CartItems.Where(c => c.Quantity <= 0m).ToList();
        foreach (var zl in zeroLines)
        {
            CartItems.Remove(zl);
        }
        RecalculateTotals();
    }

    private void RestoreCartPayload(HeldCartPayload payload)
    {
        CartItems.Clear();
        foreach (var line in payload.Lines)
        {
            InsertCartLineSortedByCategory(new CartLineViewModel(
                line.ProductId,
                line.ProductName,
                line.Barcode,
                "Autres",
                int.MaxValue,
                line.UnitPrice,
                line.Quantity,
                line.LineDiscount,
                line.VatRate,
                "Unité",
                line.IsPriceModified,
                OnCartChanged));
        }

        GlobalDiscount = payload.GlobalDiscount;
        RecalculateTotals();
    }

    private void InsertCartLineSortedByCategory(CartLineViewModel newLine)
    {
        var index = 0;
        while (index < CartItems.Count)
        {
            var current = CartItems[index];
            var orderCmp = current.CategoryDisplayOrder.CompareTo(newLine.CategoryDisplayOrder);
            if (orderCmp > 0)
            {
                break;
            }
            if (orderCmp == 0)
            {
                var catCmp = string.Compare(current.CategoryName, newLine.CategoryName, StringComparison.OrdinalIgnoreCase);
                if (catCmp > 0 || (catCmp == 0 && string.Compare(current.ProductName, newLine.ProductName, StringComparison.OrdinalIgnoreCase) > 0))
                {
                    break;
                }
            }
            index++;
        }

        CartItems.Insert(index, newLine);
    }

    private void RecalculateTotals()
    {
        decimal sub = 0m;
        decimal lineDisc = 0m;
        decimal tax = 0m;

        foreach (var item in CartItems)
        {
            var gross = PosPriceCalculator.ComputeLineGross(item.UnitPrice, item.Quantity);
            var disc = Math.Clamp(PosPriceCalculator.RoundMoney(item.LineDiscount), 0m, gross);
            var net = PosPriceCalculator.RoundMoney(gross - disc);

            sub = PosPriceCalculator.RoundMoney(sub + gross);
            lineDisc = PosPriceCalculator.RoundMoney(lineDisc + disc);
            if (_settings.IsVatEnabled)
            {
                tax = PosPriceCalculator.RoundMoney(tax + PosPriceCalculator.ComputeIncludedTaxFromTtc(net, item.VatRate));
            }
        }

        var netBeforeGlobal = PosPriceCalculator.RoundMoney(sub - lineDisc);
        var effectiveGlobal = CanApplyDiscount
            ? Math.Clamp(PosPriceCalculator.RoundMoney(GlobalDiscount), 0m, netBeforeGlobal)
            : 0m;

        Subtotal = sub;
        TotalDiscount = PosPriceCalculator.RoundMoney(lineDisc + effectiveGlobal);
        TotalAmount = PosPriceCalculator.RoundMoney(sub - TotalDiscount);
        if (_settings.IsVatEnabled && effectiveGlobal > 0m && netBeforeGlobal > 0m)
        {
            tax = PosPriceCalculator.RoundMoney(tax * (TotalAmount / netBeforeGlobal));
        }
        TaxAmount = tax;

        OnPropertyChanged(nameof(HasCartItems));
    }

    private void ShowSuccess(string message)
    {
        IsError = false;
        StatusMessage = message;
    }

    private void ShowError(string message)
    {
        IsError = true;
        StatusMessage = message;
    }
}
