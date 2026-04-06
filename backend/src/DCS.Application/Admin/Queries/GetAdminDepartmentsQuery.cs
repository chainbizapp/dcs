using DCS.Application.Admin.Commands;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Queries;

public record GetAdminDepartmentsQuery : IRequest<List<DepartmentAdminDto>>;

public class GetAdminDepartmentsQueryHandler : IRequestHandler<GetAdminDepartmentsQuery, List<DepartmentAdminDto>>
{
    private readonly IDepartmentRepository _departments;

    public GetAdminDepartmentsQueryHandler(IDepartmentRepository departments)
        => _departments = departments;

    public async Task<List<DepartmentAdminDto>> Handle(GetAdminDepartmentsQuery request, CancellationToken ct)
    {
        var items = await _departments.ListAllAsync(ct);
        return items.Select(d => new DepartmentAdminDto(d.Id, d.Name, d.Code, d.Description)).ToList();
    }
}
