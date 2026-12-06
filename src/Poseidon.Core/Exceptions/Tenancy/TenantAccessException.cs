namespace Poseidon.Core.Exceptions.Tenancy;

public class TenantAccessException : InvalidOperationException
{
    public TenantAccessException() : base("Entity does not belong to the current tenant.") { }
    public TenantAccessException(string message) : base(message) { }
}
