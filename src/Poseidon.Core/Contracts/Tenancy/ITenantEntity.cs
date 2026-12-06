namespace Poseidon.Core.Contracts.Tenancy;

public interface ITenantEntity<TTenantId>
{
    TTenantId TenantId { get; }
}
