using System.Text.Json;
using MercaPOS.Application.DTOs;
using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Domain.Interfaces;
using MercaPOS.Domain.Services;

namespace MercaPOS.Application.Services;

public sealed class PosSaleService : IPosSaleService
{
    private readonly ISaleRepository _saleRepository;
    private readonly IProductRepository _productRepository;
    private readonly IHeldCartRepository _heldCartRepository;
    private readonly IStoreSettingsRepository _settingsRepository;
    private readonly IPermissionService _permissionService;
    private readonly IAuditService _auditService;
    private readonly ICurrentSessionContext _sessionContext;
    private readonly IClock _clock;

    public PosSaleService(
        ISaleRepository saleRepository,
        IProductRepository productRepository,
        IHeldCartRepository heldCartRepository,
        IStoreSettingsRepository settingsRepository,
        IPermissionService permissionService,
        IAuditService auditService,
        ICurrentSessionContext sessionContext,
        IClock clock)
    {
        _saleRepository = saleRepository;
        _productRepository = productRepository;
        _heldCartRepository = heldCartRepository;
        _settingsRepository = settingsRepository;
        _permissionService = permissionService;
        _auditService = auditService;
        _sessionContext = sessionContext;
        _clock = clock;
    }

    public async Task<CompleteSaleResult> CompleteSaleAsync(CompleteSaleRequest request, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.PosSell, "Sale.Complete", "POS", ct);

        var currentUser = _sessionContext.CurrentUser
                          ?? throw new DomainException("Session caissier invalide.");

        if (request.Lines is null || request.Lines.Count == 0)
        {
            throw new DomainException("Le panier est vide.");
        }

        if (request.Payments is null || request.Payments.Count == 0)
        {
            throw new DomainException("Veuillez sélectionner un mode de paiement.");
        }

        var hasAnyDiscount = request.GlobalDiscount > 0m || request.Lines.Any(l => l.LineDiscount > 0m);
        if (hasAnyDiscount)
        {
            await _permissionService.EnsurePermissionAsync(PermissionCode.PosDiscount, "Sale.ApplyDiscount", "POS", ct);
        }

        var hasPriceOverrideOrManual = request.Lines.Any(l => l.IsPriceModified || l.ProductId is null);
        if (hasPriceOverrideOrManual)
        {
            await _permissionService.EnsurePermissionAsync(PermissionCode.PosModifyPrice, "Sale.ModifyPrice", "POS", ct);
        }

        var settings = await _settingsRepository.GetOrCreateDefaultAsync(ct);
        var now = _clock.UtcNow;

        var saleId = Guid.NewGuid();
        var saleLines = new List<SaleLine>(request.Lines.Count);
        var stockDeductions = new List<(Guid ProductId, decimal QuantityToDeduct)>();

        decimal subtotal = 0m;
        decimal lineDiscountTotal = 0m;
        decimal totalTax = 0m;

        foreach (var lineInput in request.Lines)
        {
            var qty = PosPriceCalculator.RoundQuantity(lineInput.Quantity);
            if (qty <= 0m)
            {
                throw new DomainException($"Quantité invalide pour '{lineInput.ProductName}'.");
            }

            decimal effectiveUnitPrice;
            decimal effectiveVatRate;
            string productName;
            string? barcode;

            if (lineInput.ProductId is Guid productId)
            {
                var product = await _productRepository.GetByIdAsync(productId, ct)
                              ?? throw new DomainException($"Produit '{lineInput.ProductName}' introuvable.");

                if (!product.IsActive)
                {
                    throw new DomainException($"Le produit '{product.Name}' est désactivé.");
                }

                effectiveUnitPrice = lineInput.IsPriceModified
                    ? PosPriceCalculator.RoundMoney(lineInput.UnitPrice)
                    : product.SalePrice;

                if (effectiveUnitPrice < 0m)
                {
                    throw new DomainException($"Prix unitaire invalide pour '{product.Name}'.");
                }

                effectiveVatRate = settings.IsVatEnabled ? product.VatRate : 0m;
                productName = product.Name;
                barcode = product.Barcode;

                if (product.TrackStock)
                {
                    stockDeductions.Add((product.Id, qty));
                }
            }
            else
            {
                productName = (lineInput.ProductName ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(productName))
                {
                    throw new DomainException("Le libellé d'un article manuel est obligatoire.");
                }

                effectiveUnitPrice = PosPriceCalculator.RoundMoney(lineInput.UnitPrice);
                if (effectiveUnitPrice <= 0m)
                {
                    throw new DomainException($"Le prix de l'article manuel '{productName}' doit être positif.");
                }

                effectiveVatRate = settings.IsVatEnabled ? lineInput.VatRate : 0m;
                barcode = lineInput.Barcode;
            }

            var lineGross = PosPriceCalculator.ComputeLineGross(effectiveUnitPrice, qty);
            var clampedLineDiscount = Math.Clamp(PosPriceCalculator.RoundMoney(lineInput.LineDiscount), 0m, lineGross);
            var lineNet = PosPriceCalculator.RoundMoney(lineGross - clampedLineDiscount);
            var lineTax = PosPriceCalculator.ComputeIncludedTaxFromTtc(lineNet, effectiveVatRate);

            subtotal = PosPriceCalculator.RoundMoney(subtotal + lineGross);
            lineDiscountTotal = PosPriceCalculator.RoundMoney(lineDiscountTotal + clampedLineDiscount);
            totalTax = PosPriceCalculator.RoundMoney(totalTax + lineTax);

            saleLines.Add(new SaleLine
            {
                Id = Guid.NewGuid(),
                SaleId = saleId,
                ProductId = lineInput.ProductId,
                ProductName = productName,
                Barcode = barcode,
                Quantity = qty,
                UnitPrice = effectiveUnitPrice,
                DiscountAmount = clampedLineDiscount,
                VatRate = effectiveVatRate,
                TaxAmount = lineTax,
                LineTotal = lineNet
            });
        }

        var netBeforeGlobalDiscount = PosPriceCalculator.RoundMoney(subtotal - lineDiscountTotal);
        var globalDiscount = Math.Clamp(PosPriceCalculator.RoundMoney(request.GlobalDiscount), 0m, netBeforeGlobalDiscount);
        var totalDiscount = PosPriceCalculator.RoundMoney(lineDiscountTotal + globalDiscount);
        var totalAmount = PosPriceCalculator.RoundMoney(subtotal - totalDiscount);

        if (globalDiscount > 0m && netBeforeGlobalDiscount > 0m && settings.IsVatEnabled)
        {
            var ratio = totalAmount / netBeforeGlobalDiscount;
            totalTax = PosPriceCalculator.RoundMoney(totalTax * ratio);
        }

        // Validation des paiements
        var payments = new List<Payment>(request.Payments.Count);
        decimal totalPaid = 0m;
        foreach (var p in request.Payments)
        {
            var amount = PosPriceCalculator.RoundMoney(p.Amount);
            if (amount <= 0m)
            {
                throw new DomainException("Chaque montant de paiement doit être strictement positif.");
            }

            totalPaid = PosPriceCalculator.RoundMoney(totalPaid + amount);
            payments.Add(new Payment
            {
                Id = Guid.NewGuid(),
                SaleId = saleId,
                Method = p.Method,
                Amount = amount,
                Reference = string.IsNullOrWhiteSpace(p.Reference) ? null : p.Reference.Trim(),
                PaidAtUtc = now
            });
        }

        if (totalPaid < totalAmount)
        {
            var missing = PosPriceCalculator.RoundMoney(totalAmount - totalPaid);
            throw new DomainException($"Montant reçu insuffisant. Il manque {missing:0.00} {settings.CurrencySymbol}.");
        }

        var primaryMethod = payments.Select(p => p.Method).Distinct().Count() > 1
            ? PaymentMethod.Mixed
            : payments[0].Method;

        var changeDue = PosPriceCalculator.ComputeChangeDue(totalAmount, totalPaid);
        var ticketNumber = await _saleRepository.GenerateNextTicketNumberAsync(now, ct);

        var sale = new Sale
        {
            Id = saleId,
            TicketNumber = ticketNumber,
            OccurredAtUtc = now,
            CashierUserId = currentUser.Id,
            CashierName = currentUser.FullName,
            Subtotal = subtotal,
            DiscountAmount = totalDiscount,
            TaxAmount = totalTax,
            TotalAmount = totalAmount,
            PrimaryPaymentMethod = primaryMethod,
            AmountTendered = totalPaid,
            ChangeDue = changeDue,
            Status = SaleStatus.Completed,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            Lines = saleLines,
            Payments = payments
        };

        var outcome = await _saleRepository.CompleteSaleAtomicAsync(sale, stockDeductions, ct);

        await _auditService.LogAsync(
            "Sale.Complete",
            $"Ticket:{sale.TicketNumber}",
            AuditOutcome.Success,
            newValue: $"Total={sale.TotalAmount:0.00} {settings.CurrencySymbol} | Mode={sale.PrimaryPaymentMethod}",
            ct: ct);

        return new CompleteSaleResult(outcome.Sale, outcome.LowStockWarnings);
    }

    public async Task<HeldCart> HoldCartAsync(string? label, HeldCartPayload payload, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.PosHoldResume, "Sale.Hold", "HeldCart", ct);

        var user = _sessionContext.CurrentUser ?? throw new DomainException("Session invalide.");
        if (payload.Lines.Count == 0)
        {
            throw new DomainException("Impossible de mettre un panier vide en attente.");
        }

        decimal total = 0m;
        foreach (var line in payload.Lines)
        {
            total = PosPriceCalculator.RoundMoney(total + PosPriceCalculator.ComputeLineTotal(line.UnitPrice, line.Quantity, line.LineDiscount));
        }
        total = Math.Max(0m, PosPriceCalculator.RoundMoney(total - payload.GlobalDiscount));

        var now = _clock.UtcNow;
        var cart = new HeldCart
        {
            Id = Guid.NewGuid(),
            Label = string.IsNullOrWhiteSpace(label) ? $"Attente {now.ToLocalTime():HH:mm:ss}" : label.Trim(),
            CashierUserId = user.Id,
            CashierName = user.FullName,
            TotalAmount = total,
            ItemCount = payload.Lines.Count,
            PayloadJson = JsonSerializer.Serialize(payload),
            CreatedAtUtc = now
        };

        await _heldCartRepository.AddAsync(cart, ct);
        await _auditService.LogAsync("Sale.Hold", $"HeldCart:{cart.Label}", AuditOutcome.Success, newValue: $"{cart.TotalAmount:0.00} DH", ct: ct);
        return cart;
    }

    public async Task<IReadOnlyList<HeldCart>> GetHeldCartsAsync(CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.PosHoldResume, "Sale.HoldList", "HeldCart", ct);

        var filterUser = _permissionService.HasPermission(PermissionCode.PosViewAllHistory)
            ? (Guid?)null
            : _sessionContext.CurrentUser?.Id;

        return await _heldCartRepository.GetAllAsync(filterUser, ct);
    }

    public async Task<HeldCartPayload> ResumeHeldCartAsync(Guid heldCartId, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.PosHoldResume, "Sale.Resume", $"HeldCart:{heldCartId}", ct);

        var cart = await _heldCartRepository.GetByIdAsync(heldCartId, ct)
                   ?? throw new DomainException("Vente en attente introuvable.");

        if (!_permissionService.HasPermission(PermissionCode.PosViewAllHistory) &&
            cart.CashierUserId != _sessionContext.CurrentUser?.Id)
        {
            throw new UnauthorizedOperationException(PermissionCode.PosViewAllHistory, "Vous ne pouvez reprendre que vos propres ventes en attente.");
        }

        var payload = JsonSerializer.Deserialize<HeldCartPayload>(cart.PayloadJson)
                      ?? throw new DomainException("Données de panier suspendu invalides.");

        await _heldCartRepository.DeleteAsync(heldCartId, ct);
        await _auditService.LogAsync("Sale.Resume", $"HeldCart:{cart.Label}", AuditOutcome.Success, ct: ct);
        return payload;
    }

    public async Task DeleteHeldCartAsync(Guid heldCartId, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.PosHoldResume, "Sale.DeleteHeld", $"HeldCart:{heldCartId}", ct);
        await _heldCartRepository.DeleteAsync(heldCartId, ct);
    }

    public async Task<IReadOnlyList<Sale>> GetSalesHistoryAsync(string? ticketQuery = null, int maxResults = 100, CancellationToken ct = default)
    {
        var canAll = _permissionService.HasPermission(PermissionCode.PosViewAllHistory);
        if (!canAll)
        {
            await _permissionService.EnsurePermissionAsync(PermissionCode.PosViewOwnHistory, "Sale.History", "Sales", ct);
        }

        var filterCashier = canAll ? (Guid?)null : _sessionContext.CurrentUser?.Id;
        return await _saleRepository.GetHistoryAsync(filterCashier, ticketQuery: ticketQuery, maxResults: maxResults, ct: ct);
    }

    public async Task<Sale?> GetSaleDetailsAsync(Guid saleId, CancellationToken ct = default)
    {
        var canAll = _permissionService.HasPermission(PermissionCode.PosViewAllHistory);
        if (!canAll)
        {
            await _permissionService.EnsurePermissionAsync(PermissionCode.PosViewOwnHistory, "Sale.Details", $"Sale:{saleId}", ct);
        }

        var sale = await _saleRepository.GetByIdWithDetailsAsync(saleId, ct);
        if (sale is not null && !canAll && sale.CashierUserId != _sessionContext.CurrentUser?.Id)
        {
            throw new UnauthorizedOperationException(PermissionCode.PosViewAllHistory, "Accès refusé aux ventes d'un autre caissier.");
        }

        return sale;
    }

    public async Task CancelSaleAsync(Guid saleId, string reason, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.PosCancelSale, "Sale.Cancel", $"Sale:{saleId}", ct);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Un motif d'annulation est obligatoire pour la traçabilité.");
        }

        var user = _sessionContext.CurrentUser;
        await _saleRepository.UpdateStatusWithStockRestoreAtomicAsync(
            saleId,
            SaleStatus.Cancelled,
            StockMovementType.Adjustment,
            $"Annulation : {reason.Trim()}",
            user?.Id,
            user?.Username,
            _clock.UtcNow,
            ct);

        await _auditService.LogAsync("Sale.Cancel", $"Sale:{saleId}", AuditOutcome.Success, newValue: reason.Trim(), ct: ct);
    }

    public async Task RefundSaleAsync(Guid saleId, string reason, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.PosRefund, "Sale.Refund", $"Sale:{saleId}", ct);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Un motif de remboursement est obligatoire pour la traçabilité.");
        }

        var user = _sessionContext.CurrentUser;
        await _saleRepository.UpdateStatusWithStockRestoreAtomicAsync(
            saleId,
            SaleStatus.Refunded,
            StockMovementType.Return,
            $"Remboursement : {reason.Trim()}",
            user?.Id,
            user?.Username,
            _clock.UtcNow,
            ct);

        await _auditService.LogAsync("Sale.Refund", $"Sale:{saleId}", AuditOutcome.Success, newValue: reason.Trim(), ct: ct);
    }
}
