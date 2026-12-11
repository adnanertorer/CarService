using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Adoroid.CarService.Persistence.EntityConfiguration;

public class StockCategoryConfiguration : IEntityTypeConfiguration<StockCategory>
{
    public void Configure(EntityTypeBuilder<StockCategory> builder)
    {
        builder.Property(item => item.Name).HasMaxLength(80);
        builder.Property(item => item.NormalizedName).HasMaxLength(80);
        builder.HasIndex(item => new { item.TenantId, item.NormalizedName }).IsUnique();
    }
}

public class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_StockItems_Quantity", "\"Quantity\" >= 0"));
        builder.Property(item => item.Name).HasMaxLength(150);
        builder.Property(item => item.Code).HasMaxLength(60);
        builder.Property(item => item.Brand).HasMaxLength(80);
        builder.Property(item => item.Unit).HasMaxLength(12);
        builder.Property(item => item.Quantity).HasPrecision(15, 3);
        builder.Property(item => item.PurchaseUnitPrice).HasPrecision(18, 2);
        builder.Property(item => item.SaleUnitPrice).HasPrecision(18, 2);
        builder.Property(item => item.Version).IsRowVersion();

        builder.HasOne(item => item.Supplier).WithMany()
            .HasForeignKey(item => item.SupplierId).OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(item => item.Category).WithMany()
            .HasForeignKey(item => new { item.TenantId, item.CategoryId })
            .HasPrincipalKey(category => new { category.TenantId, category.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.TenantId, item.Name, item.Id });
    }
}
