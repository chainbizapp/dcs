using DCS.Application.Common;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record CreateDepartmentCommand(
    string  Name,
    string  Code,
    string? Description
) : IRequest<DepartmentAdminDto>, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public record DepartmentAdminDto(Guid Id, string Name, string Code, string? Description);

public class CreateDepartmentCommandHandler : IRequestHandler<CreateDepartmentCommand, DepartmentAdminDto>
{
    private readonly IDepartmentRepository _departments;
    private readonly ICurrentUserService   _currentUser;
    private readonly IUnitOfWork          _uow;

    public CreateDepartmentCommandHandler(
        IDepartmentRepository departments,
        ICurrentUserService   currentUser,
        IUnitOfWork          uow)
    {
        _departments = departments;
        _currentUser = currentUser;
        _uow         = uow;
    }

    public async Task<DepartmentAdminDto> Handle(CreateDepartmentCommand request, CancellationToken ct)
    {
        var dept = Department.Create(request.Name, request.Code, request.Description, _currentUser.UserId);
        await _departments.AddAsync(dept, ct);
        await _uow.SaveChangesAsync(ct);
        return new DepartmentAdminDto(dept.Id, dept.Name, dept.Code, dept.Description);
    }
}
