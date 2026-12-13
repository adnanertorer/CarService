using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Adoroid.CarService.Persistence.EntityConfiguration;

public class StockPurchaseConfiguration : IEntityTypeConfiguration<StockPurchase>
{
    public void Configure(EntityTypeBuilder<StockPurchase> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_StockPurchases_Amounts",
            "\"PackageLitres\" > 0 AND \"PackageCount\" > 0 AND \"PackagePrice\" >= 0 AND \"RemainingLitres\" >= 0 AND \"RemainingLitres\" <= \"PackageLitres\" * \"PackageCount\""));
        builder.Property(purchase => purchase.PackageLitres).HasPrecision(15, 3);
        builder.Property(purchase => purchase.Unit).HasMaxLength(12).HasDefaultValue("litre");
        builder.Property(purchase => purchase.PackagePrice).HasPrecision(21, 5);
        builder.Property(purchase => purchase.SaleUnitPrice).HasPrecision(18, 2);
        builder.Property(purchase => purchase.RemainingLitres).HasPrecision(15, 3);
        builder.Property(purchase => purchase.SupplierInvoiceNumber).HasMaxLength(100);
        builder.Property(purchase => purchase.VatAmount).HasPrecision(18, 2);
        builder.ToTable(table => table.HasCheckConstraint("CK_StockPurchases_Vat",
            """
            ("VatRate" IS NULL AND NOT "VatIncluded" AND "VatAmount" = 0)
            OR ("VatRate" IS NOT NULL AND "VatRate" IN (1, 10, 20)
                AND "VatAmount" >= 0 AND "VatAmount" <= "PackagePrice" * ("PackageCount" / COALESCE(NULLIF("BoxesPerCarton", 0), 1)))
            """));
        builder.ToTable(table => table.HasCheckConstraint("CK_StockPurchases_Cartons",
            "\"BoxesPerCarton\" IS NULL OR ((\"Unit\" = 'litre' OR (\"Unit\" = 'adet' AND \"PackageLitres\" = 1)) " +
            "AND \"BoxesPerCarton\" > 0 AND \"PackageCount\" % NULLIF(\"BoxesPerCarton\", 0) = 0)"));
        builder.HasOne(purchase => purchase.StockItem).WithMany()
            .HasForeignKey(purchase => new { purchase.TenantId, purchase.StockItemId })
            .HasPrincipalKey(item => new { item.TenantId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(purchase => purchase.Supplier).WithMany()
            .HasForeignKey(purchase => purchase.SupplierId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockConsumptionConfiguration : IEntityTypeConfiguration<StockConsumption>
{
    public void Configure(EntityTypeBuilder<StockConsumption> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_StockConsumptions_Litres", "\"Litres\" > 0"));
        builder.Property(consumption => consumption.Litres).HasPrecision(15, 3);
        builder.HasOne(consumption => consumption.StockPurchase).WithMany()
            .HasForeignKey(consumption => new { consumption.TenantId, consumption.StockPurchaseId })
            .HasPrincipalKey(purchase => new { purchase.TenantId, purchase.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(consumption => consumption.SubService).WithMany()
            .HasForeignKey(consumption => new { consumption.TenantId, consumption.SubServiceId })
            .HasPrincipalKey(service => new { service.TenantId, service.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
