using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Adoroid.CarService.Persistence.EntityConfiguration;

public sealed class StockReturnConfiguration : IEntityTypeConfiguration<StockReturn>
{
    public void Configure(EntityTypeBuilder<StockReturn> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_StockReturns_Amounts",
            "\"Quantity\" > 0 AND \"NetAmount\" >= 0 AND \"VatAmount\" >= 0"));
        builder.Property(entry => entry.Quantity).HasPrecision(15, 3);
        builder.Property(entry => entry.NetAmount).HasPrecision(18, 2);
        builder.Property(entry => entry.VatAmount).HasPrecision(18, 2);
        builder.Property(entry => entry.Note).HasMaxLength(250);
        builder.HasOne(entry => entry.StockPurchase).WithMany()
            .HasForeignKey(entry => new { entry.TenantId, entry.StockPurchaseId })
            .HasPrincipalKey(purchase => new { purchase.TenantId, purchase.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
