using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;

namespace Adoroid.CarService.Persistence.EntityConfiguration;

public class MainServiceConfiguration : IEntityTypeConfiguration<MainService>
{
    public void Configure(EntityTypeBuilder<MainService> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Version).IsRowVersion();
        builder.Property(b => b.VehicleId).IsRequired();
        builder.Property(b => b.ServiceStatus).IsRequired();
        builder.Property(b => b.ServiceDate).IsRequired();
        builder.Property(b => b.Description).HasMaxLength(250);
        builder.Property(b => b.MaterialCost).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(b => b.Cost).IsRequired().HasPrecision(18, 2);
        builder.Property(b => b.Invoice).HasColumnType("jsonb").HasConversion(
            invoice => JsonSerializer.Serialize(invoice, (JsonSerializerOptions?)null),
            json => JsonSerializer.Deserialize<ServiceInvoice>(json, (JsonSerializerOptions?)null));
        builder.Property(b => b.Kilometers).HasPrecision(18, 2);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired().HasMaxLength(64);

        builder.Property(c => c.UpdatedBy).HasMaxLength(64);
        builder.Property(c => c.DeletedBy).HasMaxLength(64);

        builder.HasOne(b => b.Vehicle)
        .WithMany(c => c.MainServices)
        .HasForeignKey(b => b.VehicleId)
        .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.Company)
            .WithMany(c => c.MainServices)
            .HasForeignKey(b => b.TenantId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(i => new { i.VehicleId, i.TenantId });
    }
}
