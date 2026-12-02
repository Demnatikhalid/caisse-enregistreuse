using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Exceptions;
using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Application.Services;

public sealed class StoreSettingsService : IStoreSettingsService
{
    private readonly IStoreSettingsRepository _repository;
    private readonly IPermissionService _permissionService;
    private readonly IAuditService _auditService;
    private readonly IClock _clock;

    public StoreSettingsService(
        IStoreSettingsRepository repository,
        IPermissionService permissionService,
        IAuditService auditService,
        IClock clock)
    {
        _repository = repository;
        _permissionService = permissionService;
        _auditService = auditService;
        _clock = clock;
    }

    public Task<StoreSettings> GetSettingsAsync(CancellationToken ct = default) =>
        _repository.GetOrCreateDefaultAsync(ct);

    public async Task UpdateSettingsAsync(StoreSettings updated, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.SettingsManage, "Settings.Update", "StoreSettings", ct);

        if (string.IsNullOrWhiteSpace(updated.StoreName))
        {
            throw new DomainException("Le nom du commerce est obligatoire.");
        }

        if (updated.DefaultVatRate < 0m || updated.DefaultVatRate > 100m)
        {
            throw new DomainException("Le taux de TVA doit être compris entre 0 % et 100 %.");
        }

        if (updated.InactivityTimeoutMinutes < 1 || updated.InactivityTimeoutMinutes > 480)
        {
            throw new DomainException("Le délai d'inactivité doit être compris entre 1 et 480 minutes.");
        }

        var current = await _repository.GetOrCreateDefaultAsync(ct);
        var oldSummary = $"{current.StoreName} | {current.CurrencyCode} | TVA={(current.IsVatEnabled ? current.DefaultVatRate : 0)}%";

        current.StoreName = updated.StoreName.Trim();
        current.Slogan = updated.Slogan.Trim();
        current.Address = updated.Address.Trim();
        current.Phone = updated.Phone.Trim();
        current.LegalInfo = updated.LegalInfo.Trim();
        current.LogoPath = updated.LogoPath;
        current.Country = updated.Country.Trim();
        current.CurrencyCode = updated.CurrencyCode.Trim();
        current.CurrencySymbol = updated.CurrencySymbol.Trim();
        current.Language = updated.Language.Trim();
        current.DateFormat = updated.DateFormat.Trim();
        current.IsVatEnabled = updated.IsVatEnabled;
        current.DefaultVatRate = decimal.Round(updated.DefaultVatRate, 2, MidpointRounding.AwayFromZero);
        current.Sector = updated.Sector;
        current.InactivityTimeoutMinutes = updated.InactivityTimeoutMinutes;
        current.MaxFailedLoginAttempts = Math.Clamp(updated.MaxFailedLoginAttempts, 3, 20);
        current.LockoutMinutes = Math.Clamp(updated.LockoutMinutes, 1, 120);
        current.UpdatedAtUtc = _clock.UtcNow;

        await _repository.UpdateAsync(current, ct);

        var newSummary = $"{current.StoreName} | {current.CurrencyCode} | TVA={(current.IsVatEnabled ? current.DefaultVatRate : 0)}%";
        await _auditService.LogAsync("Settings.Update", "StoreSettings", AuditOutcome.Success, oldSummary, newSummary, ct: ct);
    }
}
