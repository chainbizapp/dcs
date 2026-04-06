using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Queries;

public record GetRolesQuery : IRequest<List<RoleDto>>;

public record RoleDto(Guid Id, string Name, string? Description, List<string> Permissions, bool IsSystem);

public class GetRolesQueryHandler : IRequestHandler<GetRolesQuery, List<RoleDto>>
{
    private readonly IRoleRepository _roles;

    public GetRolesQueryHandler(IRoleRepository roles) => _roles = roles;

    public async Task<List<RoleDto>> Handle(GetRolesQuery request, CancellationToken ct)
    {
        var roles = await _roles.ListAllAsync(ct);
        return roles.Select(r => new RoleDto(r.Id, r.Name, r.Description, r.Permissions, r.IsSystem)).ToList();
    }
}
