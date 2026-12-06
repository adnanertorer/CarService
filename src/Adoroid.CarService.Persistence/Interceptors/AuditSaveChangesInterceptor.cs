using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Poseidon.Core.Abstracts.Entites;
using Poseidon.Core.Contracts.Auth;

namespace Adoroid.CarService.Persistence.Interceptors;

internal class AuditSaveChangesInterceptor(ICurrentUserProvider<Guid> currentUserProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
       DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (!result.HasResult && eventData.Context is { } context)
            ApplyAudit(context);

        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
       DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!result.HasResult && eventData.Context is { } context)
            ApplyAudit(context);

        return ValueTask.FromResult(result);
    }

    private void ApplyAudit(DbContext dbContext)
    {
        var now = DateTime.UtcNow;
        var userId = currentUserProvider.UserId;

        foreach(var entry in dbContext.ChangeTracker.Entries<AuditableEntity<Guid>>().ToList())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.SetAuditCreated(now, userId);
                    if (entry.Entity is SoftDeletableEntity<Guid> { IsDeleted: true } deleted)
                        deleted.SetAuditDeleted(now, userId);
                    break;

                case EntityState.Modified:
                    entry.Property(entity => entity.CreatedAt).IsModified = false;
                    entry.Property(entity => entity.CreatedBy).IsModified = false;
                    entry.Entity.SetAuditUpdated(now, userId);
                    entry.Property(entity => entity.UpdatedAt).IsModified = true;
                    entry.Property(entity => entity.UpdatedBy).IsModified = true;
                    ApplyDeletionAudit(entry, now, userId);
                    break;
            }
        }
    }

    private static void ApplyDeletionAudit(EntityEntry<AuditableEntity<Guid>> entry, DateTimeOffset now, Guid userId)
    {
        if (entry.Entity is not SoftDeletableEntity<Guid> entity)
            return;

        var wasDeleted = entry.Property<bool>(nameof(SoftDeletableEntity<Guid>.IsDeleted)).OriginalValue;
        var deletedAt = entry.Property(nameof(SoftDeletableEntity<Guid>.DeletedAt));
        var deletedBy = entry.Property(nameof(SoftDeletableEntity<Guid>.DeletedBy));

        if (entity.IsDeleted && (!wasDeleted || entity.DeletedAt is null))
        {
            entity.SetAuditDeleted(now, userId);
            deletedAt.IsModified = true;
            deletedBy.IsModified = true;
        }
        else if (entity.IsDeleted == wasDeleted)
        {
            deletedAt.IsModified = false;
            deletedBy.IsModified = false;
        }
    }
}
