using System.Linq.Expressions;
using Product.Domain.Products;

namespace Product.Application.Stock;

public record StockMovementResponse(
    int Id,
    StockMovementType Type,
    int Change,
    int Balance,
    string? Reason,
    int? UserId,
    string? UserName,
    DateTimeOffset CreatedAt)
{
    public static readonly Expression<Func<StockMovement, StockMovementResponse>> Projection = m =>
        new StockMovementResponse(m.Id, m.Type, m.Change, m.Balance, m.Reason, m.UserId, m.UserName, m.CreatedAt);
}
