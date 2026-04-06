using DCS.Application.Common;
using DCS.Application.Common.Exceptions;
using DCS.Application.Interfaces;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record UpdateCategoryCommand(
    Guid    Id,
    string  Name,
    string  Code,
    string? Description,
    Guid?   WorkflowTemplateId,
    int?    RetentionMonths
) : IRequest, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand>
{
    private readonly IDocumentCategoryRepository _categories;
    private readonly IUnitOfWork                _uow;

    public UpdateCategoryCommandHandler(IDocumentCategoryRepository categories, IUnitOfWork uow)
    {
        _categories = categories;
        _uow        = uow;
    }

    public async Task Handle(UpdateCategoryCommand request, CancellationToken ct)
    {
        var category = await _categories.GetByIdAsync(request.Id, ct)
                       ?? throw new NotFoundException("DocumentCategory", request.Id);

        category.Update(request.Name, request.Code, request.Description,
            request.WorkflowTemplateId, request.RetentionMonths);

        await _categories.UpdateAsync(category, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
