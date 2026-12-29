using Product.Domain.Categories;
using Product.Domain.SeedWorks;

namespace Product.Domain.Products;

// "ProductItem" porque "Product" colide com o namespace raiz da solution.
public class ProductItem : EntityInt32, IAggregateRoot
{
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 2000;
    public const int SkuMaxLength = 50;
    public const int PricePrecision = 18;
    public const int PriceScale = 2;

    public string Name { get; private set; }
    public string? Description { get; private set; }
    public string Sku { get; private set; }
    public decimal Price { get; private set; }
    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    public ProductItem(string name, string? description, string sku, decimal price, int categoryId)
    {
        Name = name.Trim();
        Description = description?.Trim();
        Sku = sku.Trim();
        Price = price;
        CategoryId = categoryId;
    }

    public void Update(string name, string? description, string sku, decimal price, int categoryId)
    {
        Name = name.Trim();
        Description = description?.Trim();
        Sku = sku.Trim();
        Price = price;
        CategoryId = categoryId;
    }

    public void ChangeStatus(bool isActive)
    {
        IsActive = isActive;
    }
}
