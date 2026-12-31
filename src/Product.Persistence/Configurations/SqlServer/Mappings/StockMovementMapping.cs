using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Product.Domain.Products;

namespace Product.Persistence.Configurations.SqlServer.Mappings;

public class StockMovementMapping : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");
        builder.Property(m => m.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Reason).HasMaxLength(StockMovement.ReasonMaxLength);
        builder.Property(m => m.UserName).HasMaxLength(StockMovement.UserNameMaxLength);
    }
}
