using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Domain.Interfaces;
using MercaPOS.Domain.Services;

namespace MercaPOS.Application.Services;

public sealed class CatalogService : ICatalogService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPermissionService _permissionService;
    private readonly IAuditService _auditService;
    private readonly ICurrentSessionContext _sessionContext;
    private readonly IClock _clock;

    public CatalogService(
        ICategoryRepository categoryRepository,
        IProductRepository productRepository,
        IPermissionService permissionService,
        IAuditService auditService,
        ICurrentSessionContext sessionContext,
        IClock clock)
    {
        _categoryRepository = categoryRepository;
        _productRepository = productRepository;
        _permissionService = permissionService;
        _auditService = auditService;
        _sessionContext = sessionContext;
        _clock = clock;
    }

    public Task<IReadOnlyList<Category>> GetCategoriesAsync(bool activeOnly = true, CancellationToken ct = default) =>
        _categoryRepository.GetAllAsync(activeOnly, ct);

    public async Task<Category> CreateCategoryAsync(string name, string colorHex = "#2463C5", CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.CategoriesManage, "Category.Create", name, ct);

        var trimmed = (name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new DomainException("Le nom de la catégorie est obligatoire.");
        }

        var existing = await _categoryRepository.GetAllAsync(activeOnly: false, ct);
        if (existing.Any(c => string.Equals(c.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"La catégorie '{trimmed}' existe déjà.");
        }

        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = trimmed,
            ColorHex = string.IsNullOrWhiteSpace(colorHex) ? "#2463C5" : colorHex.Trim(),
            DisplayOrder = existing.Count + 1,
            IsActive = true,
            CreatedAtUtc = _clock.UtcNow
        };

        await _categoryRepository.AddAsync(category, ct);
        await _auditService.LogAsync("Category.Create", $"Category:{category.Name}", AuditOutcome.Success, ct: ct);
        return category;
    }

    public Task<IReadOnlyList<Product>> SearchProductsAsync(
        string? query,
        Guid? categoryId = null,
        bool activeOnly = true,
        CancellationToken ct = default) =>
        _productRepository.SearchAsync(query, categoryId, activeOnly, maxResults: 150, ct);

    public Task<Product?> FindByBarcodeOrReferenceAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Task.FromResult<Product?>(null);
        }

        return _productRepository.FindByBarcodeOrReferenceAsync(code.Trim(), ct);
    }

    public async Task<Product> SaveProductAsync(SaveProductRequest request, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(
            PermissionCode.ProductsManage,
            request.Id is null ? "Product.Create" : "Product.Update",
            request.Name,
            ct);

        var name = (request.Name ?? string.Empty).Trim();
        var barcode = string.IsNullOrWhiteSpace(request.Barcode) ? null : request.Barcode.Trim();
        var reference = (request.Reference ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Le nom du produit est obligatoire.");
        }

        if (request.SalePrice < 0m || request.PurchasePrice < 0m)
        {
            throw new DomainException("Les prix ne peuvent pas être négatifs.");
        }

        if (request.StockQuantity < 0m || request.MinStockAlert < 0m)
        {
            throw new DomainException("Le stock et le seuil minimum ne peuvent pas être négatifs.");
        }

        if (request.VatRate < 0m || request.VatRate > 100m)
        {
            throw new DomainException("Le taux de TVA doit être compris entre 0 % et 100 %.");
        }

        if (barcode is not null && await _productRepository.ExistsBarcodeAsync(barcode, request.Id, ct))
        {
            throw new DomainException($"Le code-barres '{barcode}' est déjà attribué à un autre produit.");
        }

        if (string.IsNullOrWhiteSpace(reference))
        {
            reference = $"PRD-{_clock.UtcNow:yyyyMMdd}-{Random.Shared.Next(100, 999)}";
        }

        if (await _productRepository.ExistsReferenceAsync(reference, request.Id, ct))
        {
            throw new DomainException($"La référence '{reference}' existe déjà.");
        }

        var category = await _categoryRepository.GetByIdAsync(request.CategoryId, ct)
                       ?? throw new DomainException("Catégorie introuvable.");

        var now = _clock.UtcNow;

        if (request.Id is null)
        {
            var initialStock = PosPriceCalculator.RoundQuantity(request.StockQuantity);
            var product = new Product
            {
                Id = Guid.NewGuid(),
                Barcode = barcode,
                Reference = reference,
                Name = name,
                Description = (request.Description ?? string.Empty).Trim(),
                CategoryId = category.Id,
                PurchasePrice = PosPriceCalculator.RoundMoney(request.PurchasePrice),
                SalePrice = PosPriceCalculator.RoundMoney(request.SalePrice),
                StockQuantity = initialStock,
                MinStockAlert = PosPriceCalculator.RoundQuantity(request.MinStockAlert),
                Unit = string.IsNullOrWhiteSpace(request.Unit) ? "Unité" : request.Unit.Trim(),
                VatRate = PosPriceCalculator.RoundMoney(request.VatRate),
                TrackStock = request.TrackStock,
                IsActive = request.IsActive,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            StockMovement? initialMovement = product.TrackStock && initialStock > 0m
                ? new StockMovement
                {
                    Id = Guid.NewGuid(),
                    ProductId = product.Id,
                    MovementType = StockMovementType.Initial,
                    QuantityDelta = initialStock,
                    QuantityBefore = 0m,
                    QuantityAfter = initialStock,
                    Reason = "Stock initial à la création",
                    UserId = _sessionContext.CurrentUser?.Id,
                    Username = _sessionContext.CurrentUser?.Username,
                    OccurredAtUtc = now
                }
                : null;

            await _productRepository.AddAsync(product, initialMovement, ct);
            await _auditService.LogAsync(
                "Product.Create",
                $"Product:{product.Name}",
                AuditOutcome.Success,
                newValue: $"Prix={product.SalePrice:0.00} DH | Stock={product.StockQuantity}",
                ct: ct);

            return (await _productRepository.GetByIdAsync(product.Id, ct)) ?? product;
        }

        var existing = await _productRepository.GetByIdAsync(request.Id.Value, ct)
                       ?? throw new DomainException("Produit introuvable.");

        var oldPrice = existing.SalePrice;
        existing.Barcode = barcode;
        existing.Reference = reference;
        existing.Name = name;
        existing.Description = (request.Description ?? string.Empty).Trim();
        existing.CategoryId = category.Id;
        existing.PurchasePrice = PosPriceCalculator.RoundMoney(request.PurchasePrice);
        existing.SalePrice = PosPriceCalculator.RoundMoney(request.SalePrice);
        existing.MinStockAlert = PosPriceCalculator.RoundQuantity(request.MinStockAlert);
        existing.Unit = string.IsNullOrWhiteSpace(request.Unit) ? "Unité" : request.Unit.Trim();
        existing.VatRate = PosPriceCalculator.RoundMoney(request.VatRate);
        existing.TrackStock = request.TrackStock;
        existing.IsActive = request.IsActive;
        existing.UpdatedAtUtc = now;

        await _productRepository.UpdateAsync(existing, ct);
        await _auditService.LogAsync(
            "Product.Update",
            $"Product:{existing.Name}",
            AuditOutcome.Success,
            oldValue: $"Prix={oldPrice:0.00} DH",
            newValue: $"Prix={existing.SalePrice:0.00} DH",
            ct: ct);

        return (await _productRepository.GetByIdAsync(existing.Id, ct)) ?? existing;
    }

    public async Task SetProductActiveAsync(Guid productId, bool isActive, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.ProductsManage, "Product.SetActive", $"Product:{productId}", ct);

        var product = await _productRepository.GetByIdAsync(productId, ct)
                      ?? throw new DomainException("Produit introuvable.");

        product.IsActive = isActive;
        product.UpdatedAtUtc = _clock.UtcNow;
        await _productRepository.UpdateAsync(product, ct);

        await _auditService.LogAsync(
            "Product.SetActive",
            $"Product:{product.Name}",
            AuditOutcome.Success,
            newValue: isActive ? "Actif" : "Désactivé",
            ct: ct);
    }
}
