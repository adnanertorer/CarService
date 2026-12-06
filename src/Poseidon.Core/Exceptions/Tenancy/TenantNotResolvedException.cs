namespace Poseidon.Core.Exceptions.Tenancy;

public class TenantNotResolvedException : InvalidOperationException
{
    public TenantNotResolvedException() : base("Current tenant could not be resolved.") { }
    public TenantNotResolvedException(string message) : base(message) { }
}
