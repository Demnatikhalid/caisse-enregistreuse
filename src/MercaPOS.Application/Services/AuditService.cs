using MercaPOS.Application.Interfaces;
using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;
using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Application.Services;

public sealed class AuditService : IAuditService
{
    private readonly IAuditLogRepository _repository;
    private readonly ICurrentSessionContext _sessionContext;
    private readonly IPermissionService _permissionService;
    private readonly IClock _clock;

    public AuditService(
        IAuditLogRepository repository,
        ICurrentSessionContext sessionContext,
        IPermissionService permissionService,
        IClock clock)
    {
        _repository = repository;
        _sessionContext = sessionContext;
        _permissionService = permissionService;
        _clock = clock;
    }

    public async Task LogAsync(
        string action,
        string targetObject,
        AuditOutcome outcome = AuditOutcome.Success,
        string? oldValue = null,
        string? newValue = null,
        string? details = null,
        Guid? explicitUserId = null,
        string? explicitUsername = null,
        CancellationToken ct = default)
    {
        var entry = new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            OccurredAtUtc = _clock.UtcNow,
            UserId = explicitUserId ?? _sessionContext.CurrentUser?.Id,
            Username = explicitUsername ?? _sessionContext.CurrentUser?.Username,
            Action = action,
            TargetObject = targetObject,
            OldValue = oldValue,
            NewValue = newValue,
            Outcome = outcome,
            Details = details
        };

        await _repository.AddAsync(entry, ct);
    }

    public async Task<IReadOnlyList<AuditLogEntry>> GetRecentLogsAsync(int maxCount = 100, CancellationToken ct = default)
    {
        await _permissionService.EnsurePermissionAsync(PermissionCode.AuditLogView, "AuditLog.Read", "AuditLog", ct);
        return await _repository.GetRecentAsync(Math.Clamp(maxCount, 1, 500), ct);
    }
}
