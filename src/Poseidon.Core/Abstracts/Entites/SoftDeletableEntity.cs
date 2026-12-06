namespace Poseidon.Core.Abstracts.Entites;

public abstract class SoftDeletableEntity<TId> : AuditableEntity<TId>
{
    public bool IsDeleted { get; protected set; }
    public DateTimeOffset? DeletedAt { get; protected set; }
    public TId? DeletedBy { get; protected set; }

    public void SoftDelete() => IsDeleted = true;

    public void SoftDelete(TId? userId)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedAt = DateTimeOffset.UtcNow;
        DeletedBy = userId;
    }

    public void SetAuditDeleted(DateTimeOffset deletedAt, TId? userId)
    {
        IsDeleted = true;
        DeletedAt = deletedAt.ToUniversalTime();
        DeletedBy = userId;
    }

    public void Restore(TId? userId)
    {
        if (!IsDeleted)
        {
            return;
        }

        IsDeleted = false;
        DeletedAt = null;
        DeletedBy = default;
        MarkAsUpdated(userId);
    }
}
