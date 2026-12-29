using System.Linq.Expressions;
using Product.Domain.Products;

namespace Product.Application.Products;

public record ProductResponse(
    int Id,
    string Name,
    string? Description,
    string Sku,
    decimal Price,
    int CategoryId,
    string CategoryName,
    bool IsActive,
    int StockQuantity,
    int MinimumStock)
{
    // Expression para o EF buscar no banco somente estas colunas.
    public static readonly Expression<Func<ProductItem, ProductResponse>> Projection = p =>
        new ProductResponse(p.Id, p.Name, p.Description, p.Sku, p.Price, p.CategoryId, p.Category.Name, p.IsActive,
            p.Stock == null ? 0 : p.Stock.Quantity, p.Stock == null ? 0 : p.Stock.MinimumQuantity);
}
