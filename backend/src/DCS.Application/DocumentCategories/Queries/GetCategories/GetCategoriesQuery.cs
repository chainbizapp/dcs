using DCS.Domain.Interfaces.Repositories;
using MediatR;

namespace DCS.Application.DocumentCategories.Queries.GetCategories;

public record GetCategoriesQuery : IRequest<List<CategoryDto>>;

public record CategoryDto(Guid Id, string Name, string Code, string? Description);

public class GetCategoriesQueryHandler : IRequestHandler<GetCategoriesQuery, List<CategoryDto>>
{
    private readonly IDocumentCategoryRepository _categories;

    public GetCategoriesQueryHandler(IDocumentCategoryRepository categories) => _categories = categories;

    public async Task<List<CategoryDto>> Handle(GetCategoriesQuery request, CancellationToken ct)
    {
        var items = await _categories.ListAllAsync(ct);
        return items.Select(c => new CategoryDto(c.Id, c.Name, c.Code, c.Description)).ToList();
    }
}
