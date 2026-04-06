using DCS.Application.Common;
using DCS.Application.Common.Exceptions;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record RemoveUserRoleCommand(Guid UserId, Guid RoleId)
    : IRequest, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all", "user:manage"];
}

public class RemoveUserRoleCommandHandler : IRequestHandler<RemoveUserRoleCommand>
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork    _uow;

    public RemoveUserRoleCommandHandler(IUserRepository users, IUnitOfWork uow)
    {
        _users = users;
        _uow   = uow;
    }

    public async Task Handle(RemoveUserRoleCommand request, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(request.UserId, ct)
                   ?? throw new NotFoundException("User", request.UserId);

        await _users.RemoveRoleAsync(request.UserId, request.RoleId, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
