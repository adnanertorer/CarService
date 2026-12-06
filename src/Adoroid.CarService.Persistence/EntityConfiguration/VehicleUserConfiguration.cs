using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Adoroid.CarService.Persistence.EntityConfiguration;

public class VehicleUserConfiguration : IEntityTypeConfiguration<VehicleUser>
{
    public void Configure(EntityTypeBuilder<VehicleUser> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.VehicleId).IsRequired();
        builder.Property(b => b.UserId).IsRequired();

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired().HasMaxLength(64);

        builder.Property(c => c.UpdatedBy).HasMaxLength(64);
        builder.Property(c => c.DeletedBy).HasMaxLength(64);

        builder.HasOne(b => b.Vehicle)
            .WithMany(b => b.VehicleUsers)
            .HasForeignKey(b => b.VehicleId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(vu => vu.Customer)
             .WithMany(c => c.VehicleUsers)
             .HasForeignKey(vu => vu.CustomerId)
             .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(i => new { i.VehicleId, i.CustomerId, i.TenantId })
        .IsUnique();
    }
}
