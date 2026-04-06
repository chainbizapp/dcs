using DCS.Application.Common;
using DCS.Application.Common.Exceptions;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record AssignUserRoleCommand(Guid UserId, Guid RoleId)
    : IRequest, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all", "user:manage"];
}

public class AssignUserRoleCommandHandler : IRequestHandler<AssignUserRoleCommand>
{
    private readonly IUserRepository     _users;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork        _uow;

    public AssignUserRoleCommandHandler(
        IUserRepository     users,
        ICurrentUserService currentUser,
        IUnitOfWork        uow)
    {
        _users       = users;
        _currentUser = currentUser;
        _uow         = uow;
    }

    public async Task Handle(AssignUserRoleCommand request, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(request.UserId, ct)
                   ?? throw new NotFoundException("User", request.UserId);

        // Idempotent: skip if already assigned
        if (await _users.UserHasRoleAsync(request.UserId, request.RoleId, ct))
            return;

        var userRole = UserRole.Create(request.UserId, request.RoleId, _currentUser.UserId);
        await _users.AddRoleAsync(userRole, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
