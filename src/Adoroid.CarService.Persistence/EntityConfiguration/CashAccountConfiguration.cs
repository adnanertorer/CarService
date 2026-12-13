using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Adoroid.CarService.Persistence.EntityConfiguration;

public class CashAccountConfiguration : IEntityTypeConfiguration<CashAccount>
{
    public void Configure(EntityTypeBuilder<CashAccount> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_CashAccounts_Type", "\"Type\" IN (1, 2)"));
        builder.Property(account => account.Name).HasMaxLength(100);
        builder.Property(account => account.NormalizedName).HasMaxLength(100);
        builder.HasIndex(account => new { account.TenantId, account.NormalizedName }).IsUnique();
    }
}

public class CashEntryConfiguration : IEntityTypeConfiguration<CashEntry>
{
    public void Configure(EntityTypeBuilder<CashEntry> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("CK_CashEntries_Amount", "\"Amount\" > 0"));
        builder.Property(entry => entry.Amount).HasPrecision(18, 2);
        builder.Property(entry => entry.Description).HasMaxLength(500);
        builder.HasOne(entry => entry.StockPurchase).WithMany()
            .HasForeignKey(entry => new { entry.TenantId, entry.StockPurchaseId })
            .HasPrincipalKey(purchase => new { purchase.TenantId, purchase.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(entry => entry.MainService).WithMany()
            .HasForeignKey(entry => entry.MainServiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => entry.StockPurchaseId).IsUnique();
        builder.HasOne(entry => entry.StockReturn).WithMany()
            .HasForeignKey(entry => new { entry.TenantId, entry.StockReturnId })
            .HasPrincipalKey(stockReturn => new { stockReturn.TenantId, stockReturn.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.TenantId, entry.StockReturnId }).IsUnique();
        builder.HasOne(entry => entry.AccountingTransaction).WithMany()
            .HasForeignKey(entry => new { entry.TenantId, entry.AccountingTransactionId })
            .HasPrincipalKey(transaction => new { transaction.TenantId, transaction.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.TenantId, entry.AccountingTransactionId }).IsUnique();
        builder.HasOne(entry => entry.CashAccount).WithMany(account => account.Entries)
            .HasForeignKey(entry => new { entry.TenantId, entry.CashAccountId })
            .HasPrincipalKey(account => new { account.TenantId, account.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.TenantId, entry.RequestId }).IsUnique();
        builder.HasIndex(entry => new { entry.TenantId, entry.CashAccountId, entry.OccurredAt });
        builder.HasIndex(entry => new { entry.TenantId, entry.OccurredAt });
    }
}
