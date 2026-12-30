using Product.Domain.SeedWorks;

namespace Product.Domain.Products;

// Histórico: uma movimentação nunca é alterada, erros se corrigem com um novo ajuste.
public class StockMovement : EntityInt32
{
    public const int ReasonMaxLength = 200;

    public int ProductStockId { get; private set; }
    public ProductStock ProductStock { get; private set; } = null!;
    public StockMovementType Type { get; private set; }
    public int Change { get; private set; }
    public int Balance { get; private set; }
    public string? Reason { get; private set; }
    // Id do usuário na Authentication.API; nulo nas movimentações anteriores ao login.
    public int? UserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;

    internal StockMovement(StockMovementType type, int change, int balance, string? reason, int? userId)
    {
        Type = type;
        Change = change;
        Balance = balance;
        Reason = reason?.Trim();
        UserId = userId;
    }
}
