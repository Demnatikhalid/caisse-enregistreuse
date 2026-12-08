using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;

namespace MercaPOS.Desktop.ViewModels.Modules;

public partial class ProductsModuleViewModel : ObservableObject, IAsyncInitializableModule
{
    private readonly ICatalogService _catalogService;

    public ObservableCollection<Product> Products { get; } = [];
    public ObservableCollection<Category> Categories { get; } = [];

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private Product? _selectedProduct;

    [ObservableProperty] private Guid? _editingProductId;
    [ObservableProperty] private string _productName = string.Empty;
    [ObservableProperty] private string _barcode = string.Empty;
    [ObservableProperty] private string _reference = string.Empty;
    [ObservableProperty] private Category? _selectedCategory;
    [ObservableProperty] private decimal _purchasePrice;
    [ObservableProperty] private decimal _salePrice;
    [ObservableProperty] private decimal _stockQuantity;
    [ObservableProperty] private decimal _minStockAlert = 5m;
    [ObservableProperty] private string _unit = "Unité";
    [ObservableProperty] private decimal _vatRate = 20m;
    [ObservableProperty] private bool _trackStock = true;
    [ObservableProperty] private bool _isActive = true;

    [ObservableProperty] private string _newCategoryName = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;

    public ProductsModuleViewModel(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    public async Task InitializeAsync()
    {
        await LoadCategoriesAsync();
        await RefreshProductsAsync();
    }

    partial void OnSearchQueryChanged(string value) => _ = RefreshProductsAsync();

    partial void OnSelectedProductChanged(Product? value)
    {
        if (value is null)
        {
            return;
        }

        EditingProductId = value.Id;
        ProductName = value.Name;
        Barcode = value.Barcode ?? string.Empty;
        Reference = value.Reference;
        SelectedCategory = Categories.FirstOrDefault(c => c.Id == value.CategoryId) ?? Categories.FirstOrDefault();
        PurchasePrice = value.PurchasePrice;
        SalePrice = value.SalePrice;
        StockQuantity = value.StockQuantity;
        MinStockAlert = value.MinStockAlert;
        Unit = value.Unit;
        VatRate = value.VatRate;
        TrackStock = value.TrackStock;
        IsActive = value.IsActive;
    }

    private async Task LoadCategoriesAsync()
    {
        var cats = await _catalogService.GetCategoriesAsync(activeOnly: false);
        Categories.Clear();
        foreach (var c in cats)
        {
            Categories.Add(c);
        }
        SelectedCategory ??= Categories.FirstOrDefault();
    }

    [RelayCommand]
    private async Task RefreshProductsAsync()
    {
        var items = await _catalogService.SearchProductsAsync(SearchQuery, null, activeOnly: false);
        var prevId = SelectedProduct?.Id;
        Products.Clear();
        foreach (var p in items)
        {
            Products.Add(p);
        }
        if (prevId is Guid id)
        {
            SelectedProduct = Products.FirstOrDefault(p => p.Id == id);
        }
    }

    [RelayCommand]
    private void NewProduct()
    {
        SelectedProduct = null;
        EditingProductId = null;
        ProductName = string.Empty;
        Barcode = string.Empty;
        Reference = string.Empty;
        PurchasePrice = 0m;
        SalePrice = 0m;
        StockQuantity = 10m;
        MinStockAlert = 5m;
        Unit = "Unité";
        VatRate = 20m;
        TrackStock = true;
        IsActive = true;
        SelectedCategory = Categories.FirstOrDefault();
        StatusMessage = "Saisissez les informations du nouveau produit.";
    }

    [RelayCommand]
    private async Task SaveProductAsync()
    {
        if (SelectedCategory is null)
        {
            StatusMessage = "Sélectionnez une catégorie.";
            return;
        }

        try
        {
            var saved = await _catalogService.SaveProductAsync(new SaveProductRequest(
                EditingProductId,
                Barcode,
                Reference,
                ProductName,
                string.Empty,
                SelectedCategory.Id,
                PurchasePrice,
                SalePrice,
                StockQuantity,
                MinStockAlert,
                Unit,
                VatRate,
                TrackStock,
                IsActive));

            await RefreshProductsAsync();
            SelectedProduct = Products.FirstOrDefault(p => p.Id == saved.Id);
            StatusMessage = $"Produit '{saved.Name}' enregistré.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task AddCategoryAsync()
    {
        try
        {
            var created = await _catalogService.CreateCategoryAsync(NewCategoryName);
            NewCategoryName = string.Empty;
            await LoadCategoriesAsync();
            SelectedCategory = Categories.FirstOrDefault(c => c.Id == created.Id);
            StatusMessage = $"Catégorie '{created.Name}' ajoutée.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }
}
