namespace Poseidon.Core.Repositories;

public static class RepositoryQueryFilters
{
    /// <summary>
    /// Use this name when configuring a soft-delete query filter with HasQueryFilter.
    /// Repository queries that include deleted entities disable this filter by name.
    /// </summary>
    public const string SoftDeletion = "SoftDeletionFilter";
    public const string TenantFilter = "TenantFilter";
}
