using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Product.Application.Common;
using Product.Application.Products;
using Product.Domain.Contracts.Query;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Products;

namespace Product.Application.Stock.Queries;

public record GetStockMovementsQuery(int ProductId, int Page, int PageSize)
    : IGenericQuery<PagedResponse<StockMovementResponse>>;

public class GetStockMovementsValidator : AbstractValidator<GetStockMovementsQuery>
{
    public GetStockMovementsValidator()
    {
        RuleFor(q => q.Page).ValidPage();
        RuleFor(q => q.PageSize).ValidPageSize();
    }
}

public class GetStockMovementsHandler(IGenericRepositoryQuery repository)
    : IRequestHandler<GetStockMovementsQuery, Result<PagedResponse<StockMovementResponse>>>
{
    public async Task<Result<PagedResponse<StockMovementResponse>>> Handle(GetStockMovementsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await repository.QueryAsNoTracking<ProductItem>().AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return Result.Fail(ProductErrors.NotFound);

        var query = repository.QueryAsNoTracking<StockMovement>()
            .Where(m => m.ProductStock.ProductId == request.ProductId);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(m => m.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(StockMovementResponse.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResponse<StockMovementResponse>(items, request.Page, request.PageSize, totalCount);
    }
}
