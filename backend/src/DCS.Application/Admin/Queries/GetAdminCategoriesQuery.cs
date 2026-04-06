using DCS.Application.Admin.Commands;
using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.Admin.Queries;

public record GetAdminCategoriesQuery : IRequest<List<CategoryAdminDto>>;

public class GetAdminCategoriesQueryHandler : IRequestHandler<GetAdminCategoriesQuery, List<CategoryAdminDto>>
{
    private readonly IDocumentCategoryRepository _categories;

    public GetAdminCategoriesQueryHandler(IDocumentCategoryRepository categories)
        => _categories = categories;

    public async Task<List<CategoryAdminDto>> Handle(GetAdminCategoriesQuery request, CancellationToken ct)
    {
        var items = await _categories.ListAllAsync(ct);
        return items.Select(c => new CategoryAdminDto(
            c.Id, c.Name, c.Code, c.Description, c.WorkflowTemplateId, c.RetentionMonths
        )).ToList();
    }
}
