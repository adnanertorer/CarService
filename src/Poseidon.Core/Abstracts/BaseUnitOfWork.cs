using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;

namespace Poseidon.Core.Abstracts;

public abstract class BaseUnitOfWork<TDbContext, TCurrentUserProvider, TTenantProvider, TUserId, TTenantId>
    where TDbContext : DbContext where TCurrentUserProvider :
    ICurrentUserProvider<TUserId> where TTenantProvider : ICurrentTenantProvider<TTenantId>
{
    protected readonly TDbContext Context;
    protected readonly TCurrentUserProvider CurrentUserProvider;
    protected readonly TTenantProvider TenantProvider;

    public BaseUnitOfWork(TDbContext context, TCurrentUserProvider currentUserProvider, TTenantProvider tenantProvider)
    {
        Context = context;
        CurrentUserProvider = currentUserProvider;
        TenantProvider = tenantProvider;
    }

    public abstract Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    public abstract Task BeginTransactionAsync(CancellationToken cancellationToken);
    public abstract Task CommitWithTransactionAsync(CancellationToken cancellationToken);
    public abstract Task RollbackAsync(CancellationToken cancellationToken);
}
