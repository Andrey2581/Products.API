using Product.Domain.Categories;

namespace Product.Application.Categories;

public record CategoryResponse(int Id, string Name, string? Description, bool IsActive)
{
    public static CategoryResponse From(Category category) =>
        new(category.Id, category.Name, category.Description, category.IsActive);
}
