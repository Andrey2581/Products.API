using Product.Domain.Errors;

namespace Product.Application.Categories;

public static class CategoryErrors
{
    public static NotFoundError NotFound => new("Categoria não encontrada.");
    public static ConflictError DuplicateName => new("Já existe uma categoria com este nome.");
}
