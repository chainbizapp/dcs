namespace DCS.Domain.Exceptions;

public sealed class InsufficientPermissionException : DomainException
{
    public InsufficientPermissionException(string requiredPermission)
        : base($"Access denied. Required permission: '{requiredPermission}'.") { }
}
