using Product.Domain.SeedWorks;

namespace Product.Domain.Categories;

public class Category : EntityInt32, IAggregateRoot
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public string Name { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public Category(string name, string? description)
    {
        Name = name.Trim();
        Description = description?.Trim();
    }

    public void Update(string name, string? description)
    {
        Name = name.Trim();
        Description = description?.Trim();
    }

    public void ChangeStatus(bool isActive)
    {
        IsActive = isActive;
    }
}
