using DCS.Application.Common;
using DCS.Application.Common.Exceptions;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record DeleteCategoryCommand(Guid Id) : IRequest, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand>
{
    private readonly IDocumentCategoryRepository _categories;
    private readonly ICurrentUserService         _currentUser;
    private readonly IUnitOfWork                _uow;

    public DeleteCategoryCommandHandler(
        IDocumentCategoryRepository categories,
        ICurrentUserService         currentUser,
        IUnitOfWork                uow)
    {
        _categories  = categories;
        _currentUser = currentUser;
        _uow         = uow;
    }

    public async Task Handle(DeleteCategoryCommand request, CancellationToken ct)
    {
        var category = await _categories.GetByIdAsync(request.Id, ct)
                       ?? throw new NotFoundException("DocumentCategory", request.Id);

        if (await _categories.HasActiveDocumentsAsync(request.Id, ct))
            throw new ConflictException("Cannot delete a category that has active documents.");

        category.Delete(_currentUser.UserId);
        await _categories.UpdateAsync(category, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
