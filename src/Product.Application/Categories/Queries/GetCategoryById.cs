using FluentResults;
using MediatR;
using Product.Domain.Categories;
using Product.Domain.Contracts.Query;
using Product.Domain.Contracts.Repositories;

namespace Product.Application.Categories.Queries;

public record GetCategoryByIdQuery(int Id) : IGenericQuery<CategoryResponse>;

public class GetCategoryByIdHandler(IRepository<Category> repository)
    : IRequestHandler<GetCategoryByIdQuery, Result<CategoryResponse>>
{
    public async Task<Result<CategoryResponse>> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var category = await repository.GetByIdAsync(request.Id);

        return category is null ? Result.Fail(CategoryErrors.NotFound) : CategoryResponse.From(category);
    }
}
