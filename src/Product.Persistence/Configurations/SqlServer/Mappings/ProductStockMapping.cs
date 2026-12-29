using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Product.Domain.Products;

namespace Product.Persistence.Configurations.SqlServer.Mappings;

public class ProductStockMapping : IEntityTypeConfiguration<ProductStock>
{
    public void Configure(EntityTypeBuilder<ProductStock> builder)
    {
        builder.ToTable("ProductStocks", table =>
            table.HasCheckConstraint("CK_ProductStocks_Quantity", "[Quantity] >= 0"));
        // Só grava se o saldo ainda for o que foi lido, impedindo que saídas simultâneas o deixem errado.
        builder.Property(s => s.Quantity).IsConcurrencyToken();
        builder.HasOne<ProductItem>().WithOne(p => p.Stock).HasForeignKey<ProductStock>(s => s.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(s => s.Movements).WithOne(m => m.ProductStock).HasForeignKey(m => m.ProductStockId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
