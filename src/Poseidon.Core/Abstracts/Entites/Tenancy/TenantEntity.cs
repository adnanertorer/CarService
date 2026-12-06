using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Exceptions.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Poseidon.Core.Abstracts.Entites.Tenancy;

public abstract class TenantEntity<TId, TTenantId> : SoftDeletableEntity<TId>, ITenantEntity<TTenantId>,
    ITenantAssignable<TTenantId>
{
    public TTenantId TenantId { get; protected set; } = default!;

    protected TenantEntity()
    {
    }

    protected TenantEntity(TTenantId tenantId) { 
        if(TenantGuard.IsEmpty(tenantId))
            throw new ArgumentNullException(nameof(tenantId), "TenantId cannot be null or empty.");

        TenantId = tenantId;
    }

    public void AssignTenant(TTenantId tenantId)
    {
        if (TenantGuard.IsEmpty(tenantId))
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));

        if (!TenantGuard.IsEmpty(TenantId) && !TenantGuard.AreEqual(TenantId, tenantId))
            throw new TenantAccessException("Entity already belongs to another tenant.");

        TenantId = tenantId;
    }


}
