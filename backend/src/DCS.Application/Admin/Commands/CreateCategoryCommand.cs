using DCS.Application.Common;
using DCS.Application.Common.Exceptions;
using DCS.Application.Interfaces;
using DCS.Domain.Entities;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Commands;

public record CreateCategoryCommand(
    string  Name,
    string  Code,
    string? Description,
    Guid?   WorkflowTemplateId,
    int?    RetentionMonths
) : IRequest<CategoryAdminDto>, IRequiresPermission
{
    public IReadOnlyList<string> RequiredPermissions => ["admin:all"];
}

public record CategoryAdminDto(
    Guid    Id,
    string  Name,
    string  Code,
    string? Description,
    Guid?   WorkflowTemplateId,
    int?    RetentionMonths
);

public class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, CategoryAdminDto>
{
    private readonly IDocumentCategoryRepository _categories;
    private readonly ICurrentUserService         _currentUser;
    private readonly IUnitOfWork                _uow;

    public CreateCategoryCommandHandler(
        IDocumentCategoryRepository categories,
        ICurrentUserService         currentUser,
        IUnitOfWork                uow)
    {
        _categories  = categories;
        _currentUser = currentUser;
        _uow         = uow;
    }

    public async Task<CategoryAdminDto> Handle(CreateCategoryCommand request, CancellationToken ct)
    {
        var category = DocumentCategory.Create(
            request.Name,
            request.Code,
            request.Description,
            request.WorkflowTemplateId,
            request.RetentionMonths,
            _currentUser.UserId);

        await _categories.AddAsync(category, ct);
        await _uow.SaveChangesAsync(ct);

        return new CategoryAdminDto(category.Id, category.Name, category.Code,
            category.Description, category.WorkflowTemplateId, category.RetentionMonths);
    }
}
