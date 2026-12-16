using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Services;

namespace MercaPOS.Desktop.ViewModels.Modules;

public sealed partial class CategoryFilterItem : ObservableObject
{
    public Guid? CategoryId { get; }
    public string Name { get; }
    public string ColorHex { get; }

    [ObservableProperty]
    private bool _isSelected;

    public CategoryFilterItem(Guid? categoryId, string name, string colorHex, bool isSelected = false)
    {
        CategoryId = categoryId;
        Name = name;
        ColorHex = colorHex;
        _isSelected = isSelected;
    }
}

public sealed partial class CartLineViewModel : ObservableObject
{
    private readonly Action _onChanged;

    public Guid? ProductId { get; }
    public string ProductName { get; }
    public string? Barcode { get; }
    public string CategoryName { get; }
    public int CategoryDisplayOrder { get; }
    public string Unit { get; }
    public decimal VatRate { get; }
    public bool IsPriceModified { get; }

    [ObservableProperty]
    private decimal _quantity;

    [ObservableProperty]
    private decimal _unitPrice;

    [ObservableProperty]
    private decimal _lineDiscount;

    public decimal LineTotal => PosPriceCalculator.ComputeLineTotal(UnitPrice, Quantity, LineDiscount);

    public CartLineViewModel(
        Guid? productId,
        string productName,
        string? barcode,
        string categoryName,
        int categoryDisplayOrder,
        decimal unitPrice,
        decimal quantity,
        decimal lineDiscount,
        decimal vatRate,
        string unit,
        bool isPriceModified,
        Action onChanged)
    {
        ProductId = productId;
        ProductName = productName;
        Barcode = barcode;
        CategoryName = string.IsNullOrWhiteSpace(categoryName) ? "Autres" : categoryName;
        CategoryDisplayOrder = categoryDisplayOrder;
        _unitPrice = PosPriceCalculator.RoundMoney(unitPrice);
        _quantity = PosPriceCalculator.RoundQuantity(quantity);
        _lineDiscount = PosPriceCalculator.RoundMoney(lineDiscount);
        VatRate = vatRate;
        Unit = unit;
        IsPriceModified = isPriceModified;
        _onChanged = onChanged;
    }

    partial void OnQuantityChanged(decimal value)
    {
        OnPropertyChanged(nameof(LineTotal));
        _onChanged();
    }

    partial void OnUnitPriceChanged(decimal value)
    {
        OnPropertyChanged(nameof(LineTotal));
        _onChanged();
    }

    partial void OnLineDiscountChanged(decimal value)
    {
        OnPropertyChanged(nameof(LineTotal));
        _onChanged();
    }

    [RelayCommand]
    private void Increment() => Quantity = PosPriceCalculator.RoundQuantity(Quantity + 1m);

    [RelayCommand]
    private void Decrement()
    {
        if (Quantity > 1m)
        {
            Quantity = PosPriceCalculator.RoundQuantity(Quantity - 1m);
        }
        else
        {
            Quantity = 0m;
        }
    }

    public CartLineInput ToInput() =>
        new(ProductId, ProductName, Barcode, Quantity, UnitPrice, LineDiscount, VatRate, IsPriceModified);
}

public sealed partial class PaymentDialogViewModel : ObservableObject
{
    public decimal TotalAmount { get; }
    public string CurrencySymbol { get; }

    [ObservableProperty]
    private PaymentMethod _selectedMethod = PaymentMethod.Cash;

    [ObservableProperty]
    private decimal _cashAmount;

    [ObservableProperty]
    private decimal _cardAmount;

    [ObservableProperty]
    private decimal _otherAmount;

    [ObservableProperty]
    private string _paymentReference = string.Empty;

    [ObservableProperty]
    private TicketPaperWidth _selectedPaperWidth = TicketPaperWidth.Mm80;

    [ObservableProperty]
    private bool _showReceiptAfterSale = true;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public bool IsCashMode => SelectedMethod == PaymentMethod.Cash;
    public bool IsCardMode => SelectedMethod == PaymentMethod.Card;
    public bool IsOtherMode => SelectedMethod == PaymentMethod.Other;
    public bool IsMixedMode => SelectedMethod == PaymentMethod.Mixed;

    public decimal TotalTendered => SelectedMethod switch
    {
        PaymentMethod.Cash => PosPriceCalculator.RoundMoney(CashAmount),
        PaymentMethod.Card => PosPriceCalculator.RoundMoney(CardAmount),
        PaymentMethod.Other => PosPriceCalculator.RoundMoney(OtherAmount),
        PaymentMethod.Mixed => PosPriceCalculator.RoundMoney(CashAmount + CardAmount),
        _ => 0m
    };

    public decimal ChangeDue => PosPriceCalculator.ComputeChangeDue(TotalAmount, TotalTendered);

    public IReadOnlyList<TicketPaperWidth> PaperWidths { get; } = [TicketPaperWidth.Mm80, TicketPaperWidth.Mm58];

    public PaymentDialogViewModel(decimal totalAmount, string currencySymbol)
    {
        TotalAmount = PosPriceCalculator.RoundMoney(totalAmount);
        CurrencySymbol = string.IsNullOrWhiteSpace(currencySymbol) ? "DH" : currencySymbol;
        _cashAmount = TotalAmount;
        _cardAmount = TotalAmount;
        _otherAmount = TotalAmount;
    }

    partial void OnSelectedMethodChanged(PaymentMethod value)
    {
        if (value == PaymentMethod.Mixed)
        {
            CashAmount = TotalAmount;
            CardAmount = 0m;
        }
        else if (value == PaymentMethod.Cash)
        {
            CashAmount = TotalAmount;
        }
        else if (value == PaymentMethod.Card)
        {
            CardAmount = TotalAmount;
        }
        else
        {
            OtherAmount = TotalAmount;
        }

        OnPropertyChanged(nameof(IsCashMode));
        OnPropertyChanged(nameof(IsCardMode));
        OnPropertyChanged(nameof(IsOtherMode));
        OnPropertyChanged(nameof(IsMixedMode));
        RefreshComputed();
    }

    partial void OnCashAmountChanged(decimal value) => RefreshComputed();
    partial void OnCardAmountChanged(decimal value) => RefreshComputed();
    partial void OnOtherAmountChanged(decimal value) => RefreshComputed();

    private void RefreshComputed()
    {
        ErrorMessage = string.Empty;
        OnPropertyChanged(nameof(TotalTendered));
        OnPropertyChanged(nameof(ChangeDue));
    }

    [RelayCommand]
    private void SetQuickCash(string amountText)
    {
        SelectedMethod = PaymentMethod.Cash;
        if (string.Equals(amountText, "EXACT", StringComparison.OrdinalIgnoreCase))
        {
            CashAmount = TotalAmount;
            return;
        }

        if (decimal.TryParse(amountText, out var parsed))
        {
            CashAmount = parsed;
        }
    }

    public IReadOnlyList<PaymentPartInput>? BuildValidatedPayments()
    {
        ErrorMessage = string.Empty;

        if (TotalTendered < TotalAmount)
        {
            var missing = PosPriceCalculator.RoundMoney(TotalAmount - TotalTendered);
            ErrorMessage = $"Montant insuffisant : il manque {missing:0.00} {CurrencySymbol}.";
            return null;
        }

        var parts = new List<PaymentPartInput>();
        switch (SelectedMethod)
        {
            case PaymentMethod.Cash:
                parts.Add(new PaymentPartInput(PaymentMethod.Cash, CashAmount));
                break;
            case PaymentMethod.Card:
                parts.Add(new PaymentPartInput(PaymentMethod.Card, CardAmount, PaymentReference));
                break;
            case PaymentMethod.Other:
                parts.Add(new PaymentPartInput(PaymentMethod.Other, OtherAmount, PaymentReference));
                break;
            case PaymentMethod.Mixed:
                if (CashAmount > 0m)
                {
                    parts.Add(new PaymentPartInput(PaymentMethod.Cash, CashAmount));
                }
                if (CardAmount > 0m)
                {
                    parts.Add(new PaymentPartInput(PaymentMethod.Card, CardAmount, PaymentReference));
                }
                break;
        }

        if (parts.Count == 0)
        {
            ErrorMessage = "Saisissez au moins un montant positif.";
            return null;
        }

        return parts;
    }
}
