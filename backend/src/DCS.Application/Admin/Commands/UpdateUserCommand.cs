using DCS.Application.Common;
using DCS.Application.Common.Exceptions;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record UpdateUserCommand(
    Guid    Id,
    string  Position,
    string? PhoneNumber,
    string? NotificationEmail,
    Guid?   DepartmentId,
    string? Alias
) : IRequest, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand>
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork     _uow;

    public UpdateUserCommandHandler(IUserRepository users, IUnitOfWork uow)
    {
        _users = users;
        _uow   = uow;
    }

    public async Task Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(request.Id, ct)
                   ?? throw new NotFoundException("User", request.Id);

        user.UpdateDetails(
            request.Position,
            request.PhoneNumber,
            request.NotificationEmail,
            request.DepartmentId,
            request.Alias);

        await _users.UpdateAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
