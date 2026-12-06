namespace Poseidon.Core.Contracts.Tenancy;

internal interface ITenantAssignable<TTenantId>
{
    void AssignTenant(TTenantId tenantId);
}
