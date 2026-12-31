using FluentResults;
using Product.Domain.Errors;
using Product.Domain.SeedWorks;

namespace Product.Domain.Products;

public class ProductStock : EntityInt32
{
    private readonly List<StockMovement> _movements = [];

    public int ProductId { get; private set; }
    public int Quantity { get; private set; }
    public int MinimumQuantity { get; private set; }
    public IReadOnlyCollection<StockMovement> Movements => _movements;

    internal ProductStock() { }

    // Em um ajuste, quantity é o saldo contado; em entrada e saída, é quanto entrou ou saiu.
    internal Result<StockMovement> Move(StockMovementType type, int quantity, string? reason, int userId, string? userName)
    {
        var balance = type switch
        {
            StockMovementType.Entry => (long)Quantity + quantity,
            StockMovementType.Exit => (long)Quantity - quantity,
            StockMovementType.Adjustment => quantity,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        if (balance < 0)
            return Result.Fail(new ConflictError($"Saldo insuficiente. Disponível: {Quantity}."));
        if (balance > int.MaxValue)
            return Result.Fail(new ValidationError(nameof(Quantity), "O saldo ultrapassa o limite permitido."));

        var movement = new StockMovement(type, (int)balance - Quantity, (int)balance, reason, userId, userName);
        Quantity = (int)balance;
        _movements.Add(movement);

        return movement;
    }

    internal void SetMinimum(int minimumQuantity)
    {
        MinimumQuantity = minimumQuantity;
    }
}
