using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Product.Domain.Products;

namespace Product.Persistence.Configurations.SqlServer.Mappings;

public class ProductItemMapping : IEntityTypeConfiguration<ProductItem>
{
    public void Configure(EntityTypeBuilder<ProductItem> builder)
    {
        builder.ToTable("Products");
        builder.Property(p => p.Name).HasMaxLength(ProductItem.NameMaxLength);
        builder.Property(p => p.Description).HasMaxLength(ProductItem.DescriptionMaxLength);
        builder.Property(p => p.Sku).HasMaxLength(ProductItem.SkuMaxLength);
        builder.Property(p => p.Price).HasPrecision(ProductItem.PricePrecision, ProductItem.PriceScale);
        builder.HasIndex(p => p.Sku).IsUnique();
        builder.HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}
