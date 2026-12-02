using MercaPOS.Domain.Enums;

namespace MercaPOS.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

public sealed class UnauthorizedOperationException : DomainException
{
    public PermissionCode RequiredPermission { get; }

    public UnauthorizedOperationException(PermissionCode requiredPermission, string? message = null)
        : base(message ?? $"Accès refusé : la permission '{requiredPermission}' est requise.")
    {
        RequiredPermission = requiredPermission;
    }
}

public sealed class AuthenticationException : DomainException
{
    public AuthenticationException(string message) : base(message) { }
}
