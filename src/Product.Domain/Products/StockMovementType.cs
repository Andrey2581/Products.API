using System.Text.Json.Serialization;

namespace Product.Domain.Products;

// Começa em 1 para que um tipo não informado (0) seja inválido.
[JsonConverter(typeof(JsonStringEnumConverter<StockMovementType>))]
public enum StockMovementType
{
    Entry = 1,
    Exit = 2,
    Adjustment = 3
}
