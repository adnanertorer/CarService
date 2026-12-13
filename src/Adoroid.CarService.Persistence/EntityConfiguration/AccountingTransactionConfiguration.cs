using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Adoroid.CarService.Persistence.EntityConfiguration;

public class AccountingTransactionConfiguration : IEntityTypeConfiguration<AccountingTransaction>
{
    public void Configure(EntityTypeBuilder<AccountingTransaction> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.AccountOwnerId).IsRequired();
        builder.Property(b => b.AccountOwnerType).IsRequired();
        builder.Property(b => b.TransactionType).IsRequired();
        builder.Property(b => b.ReferenceNumber).HasMaxLength(50);
        builder.HasIndex(b => new { b.TenantId, b.TransactionType, b.ReferenceNumber }).IsUnique();
        builder.Property(b => b.Claim).IsRequired().HasPrecision(18,2);
        builder.Property(b => b.Debt).IsRequired().HasPrecision(18, 2);
        builder.Property(b => b.Balance).IsRequired().HasPrecision(18, 2);
        builder.Property(b => b.TransactionDate).IsRequired();
        builder.Property(b => b.Description).HasMaxLength(250);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired().HasMaxLength(64);

        builder.Property(c => c.UpdatedBy).HasMaxLength(64);
        builder.Property(c => c.DeletedBy).HasMaxLength(64);

        builder.HasOne(b => b.Company)
         .WithMany(c => c.AccountingTransactions)
         .HasForeignKey(b => b.TenantId)
         .OnDelete(DeleteBehavior.NoAction);
    }
}
