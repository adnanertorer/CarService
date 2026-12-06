namespace Poseidon.Core.Contracts.Tenancy;

public interface ICurrentTenantProvider<TId>
{
    TId TenantId { get; }
}
