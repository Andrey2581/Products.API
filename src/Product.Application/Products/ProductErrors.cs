using Product.Domain.Errors;

namespace Product.Application.Products;

public static class ProductErrors
{
    public static NotFoundError NotFound => new("Produto não encontrado.");
    public static ConflictError DuplicateSku => new("Já existe um produto com este SKU.");
    public static ValidationError InvalidCategory => new("CategoryId", "Categoria inexistente ou inativa.");
}
