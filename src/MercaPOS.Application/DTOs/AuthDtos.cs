using MercaPOS.Domain.Entities;
using MercaPOS.Domain.Enums;

namespace MercaPOS.Application.DTOs;

public sealed record LoginResult(
    bool Success,
    User? User = null,
    UserSession? Session = null,
    string? ErrorMessage = null,
    bool IsLockedOut = false,
    DateTime? LockoutEndUtc = null);

public sealed record UserSummaryDto(
    Guid Id,
    string FullName,
    string Username,
    UserRole Role,
    bool IsActive,
    DateTime? LastLoginUtc,
    int FailedLoginAttempts,
    DateTime? LockoutEndUtc);

public sealed record CreateUserRequest(
    string FullName,
    string Username,
    string PlainPassword,
    UserRole Role);

public sealed record NavigationModuleDescriptor(
    string Key,
    string Title,
    string Subtitle,
    string IconKey,
    PermissionCode? RequiredPermission,
    bool IsImplementedInCurrentPhase);
