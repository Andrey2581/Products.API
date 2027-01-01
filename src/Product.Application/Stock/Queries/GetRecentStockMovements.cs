using FluentResults;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Product.Domain.Contracts.Query;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Products;

namespace Product.Application.Stock.Queries;

public record GetRecentStockMovementsQuery : IGenericQuery<List<RecentStockMovementResponse>>;

public record RecentStockMovementResponse(
    int Id, int ProductId, string ProductName, int Change, string? UserName, DateTimeOffset CreatedAt);

public class GetRecentStockMovementsHandler(IGenericRepositoryQuery repository)
    : IRequestHandler<GetRecentStockMovementsQuery, Result<List<RecentStockMovementResponse>>>
{
    private const int Count = 5;

    public async Task<Result<List<RecentStockMovementResponse>>> Handle(GetRecentStockMovementsQuery request,
        CancellationToken cancellationToken)
    {
        return await repository.QueryAsNoTracking<StockMovement>()
            .OrderByDescending(m => m.Id)
            .Take(Count)
            .Join(repository.QueryAsNoTracking<ProductItem>(), m => m.ProductStock.ProductId, p => p.Id,
                (m, p) => new { Movement = m, Product = p })
            // O JOIN não garante a ordem do Take.
            .OrderByDescending(x => x.Movement.Id)
            .Select(x => new RecentStockMovementResponse(x.Movement.Id, x.Product.Id, x.Product.Name,
                x.Movement.Change, x.Movement.UserName, x.Movement.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
