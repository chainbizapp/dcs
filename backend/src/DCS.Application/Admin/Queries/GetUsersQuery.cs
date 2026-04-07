using DCS.Application.Common.Models;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Queries;

public record GetUsersQuery(
    string? Q,
    Guid?   RoleId,
    Guid?   DepartmentId,
    int     Page     = 1,
    int     PageSize = 25
) : IRequest<PaginatedResult<UserAdminDto>>;

public record UserAdminDto(
    Guid              Id,
    string            DisplayName,
    string?           Alias,
    string            Email,
    string?           Position,
    string?           PhoneNumber,
    string?           NotificationEmail,
    Guid?             DepartmentId,
    bool              IsActive,
    List<UserRoleDto> Roles
);

public record UserRoleDto(Guid RoleId, string RoleName);

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, PaginatedResult<UserAdminDto>>
{
    private readonly IUserRepository _users;

    public GetUsersQueryHandler(IUserRepository users) => _users = users;

    public async Task<PaginatedResult<UserAdminDto>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, total) = await _users.SearchAsync(
            request.Q, request.RoleId, request.DepartmentId, request.Page, pageSize, ct);

        var dtos = items.Select(u => new UserAdminDto(
            u.Id,
            u.DisplayName,
            u.Alias,
            u.Email,
            u.Position,
            u.PhoneNumber,
            u.NotificationEmail,
            u.DepartmentId,
            u.IsActive,
            u.UserRoles.Select(ur => new UserRoleDto(ur.RoleId, ur.Role?.Name ?? string.Empty)).ToList()
        )).ToList();

        return new PaginatedResult<UserAdminDto>(dtos, total, request.Page, pageSize);
    }
}
