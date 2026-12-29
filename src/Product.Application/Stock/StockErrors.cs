using Product.Domain.Errors;

namespace Product.Application.Stock;

public static class StockErrors
{
    public static ConflictError ChangedMeanwhile =>
        new("O estoque foi alterado por outra operação. Confira o saldo e tente novamente.");
}
