namespace Poseidon.Core.Abstracts.Entites;

public abstract class AuditableEntity<TId> : BasicEntity<TId>
{
    public DateTimeOffset CreatedAt { get; protected set; } = DateTimeOffset.UtcNow;
    public TId? CreatedBy { get; protected set; }
    public DateTimeOffset? UpdatedAt { get; protected set; }
    public TId? UpdatedBy { get; protected set; }

    public void SetCreatedBy(TId? userId)
    {
        CreatedBy = userId;
    }

    public void SetAuditCreated(DateTimeOffset createdAt, TId? userId)
    {
        CreatedAt = createdAt.ToUniversalTime();
        CreatedBy = userId;
    }

    public void MarkAsUpdated(TId? userId)
    {
        UpdatedAt = DateTimeOffset.UtcNow;
        UpdatedBy = userId;
    }

    public void SetAuditUpdated(DateTimeOffset updatedAt, TId? userId)
    {
        UpdatedAt = updatedAt.ToUniversalTime();
        UpdatedBy = userId;
    }
}