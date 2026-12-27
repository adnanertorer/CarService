using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Adoroid.CarService.Persistence.EntityConfiguration;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Name).IsRequired().HasMaxLength(50);
        builder.Property(b => b.Surname).IsRequired().HasMaxLength(50);
        builder.Property(b => b.Password).IsRequired().HasMaxLength(256);
        builder.Property(b => b.Email).IsRequired().HasMaxLength(60);
        builder.Property(b => b.PhoneNumber).IsRequired().HasMaxLength(20);
        builder.Property(b => b.RefreshToken).HasMaxLength(150);
        builder.Property(b => b.OtpCodeHash).HasMaxLength(128);
        builder.Property(b => b.IsActive).HasDefaultValue(false);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired().HasMaxLength(64);

        builder.Property(c => c.UpdatedBy).HasMaxLength(64);
        builder.Property(c => c.DeletedBy).HasMaxLength(64);

        builder.HasIndex(i => new { i.Email, i.PhoneNumber, i.TenantId })
           .IsUnique();
    }
}
