namespace DCS.Application.Interfaces;

public interface ICurrentUserService
{
    Guid UserId { get; }
    string DisplayName { get; }
    string? Alias { get; }
    string? IpAddress { get; }
    string CorrelationId { get; }
    IReadOnlyList<string> Permissions { get; }
    bool HasPermission(string permission);
}
