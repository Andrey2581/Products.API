using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Product.Application.Common;
using Product.Domain.Contracts.Query;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Products;

namespace Product.Application.Products.Queries;

public record GetProductsQuery(
    string? Search, int? CategoryId, bool? IsActive, bool? LowStock, int Page = 1, int PageSize = 20)
    : IGenericQuery<PagedResponse<ProductResponse>>;

public class GetProductsValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsValidator()
    {
        RuleFor(q => q.Page).ValidPage();
        RuleFor(q => q.PageSize).ValidPageSize();
    }
}

public class GetProductsHandler(IGenericRepositoryQuery repository)
    : IRequestHandler<GetProductsQuery, Result<PagedResponse<ProductResponse>>>
{
    public async Task<Result<PagedResponse<ProductResponse>>> Handle(GetProductsQuery request,
        CancellationToken cancellationToken)
    {
        var query = repository.QueryAsNoTracking<ProductItem>();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));
        }

        if (request.CategoryId is not null)
            query = query.Where(p => p.CategoryId == request.CategoryId);

        if (request.IsActive is not null)
            query = query.Where(p => p.IsActive == request.IsActive);

        if (request.LowStock is not null)
            query = query.Where(p =>
                (p.Stock != null && p.Stock.Quantity < p.Stock.MinimumQuantity) == request.LowStock);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(ProductResponse.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResponse<ProductResponse>(items, request.Page, request.PageSize, totalCount);
    }
}
