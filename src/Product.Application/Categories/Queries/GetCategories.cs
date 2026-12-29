using FluentResults;
using MediatR;
using Product.Domain.Categories;
using Product.Domain.Contracts.Query;
using Product.Domain.Contracts.Repositories;

namespace Product.Application.Categories.Queries;

public record GetCategoriesQuery(bool? IsActive) : IGenericQuery<List<CategoryResponse>>;

public class GetCategoriesHandler(IRepository<Category> repository)
    : IRequestHandler<GetCategoriesQuery, Result<List<CategoryResponse>>>
{
    public async Task<Result<List<CategoryResponse>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
    {
        // shortcut: lista completa, sem paginação; paginar se passar de algumas centenas de categorias.
        var categories = await repository.GetListByCriteriaAsync(
            c => request.IsActive == null || c.IsActive == request.IsActive);

        return categories.OrderBy(c => c.Name).Select(CategoryResponse.From).ToList();
    }
}
