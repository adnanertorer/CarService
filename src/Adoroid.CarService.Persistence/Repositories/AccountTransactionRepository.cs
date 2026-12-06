using Adoroid.CarService.Application.Features.AccountTransactions.Abstracts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class AccountTransactionRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<AccountingTransaction, Guid, CarServiceDbContext, Guid>
    (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IAccountTransactionRepository
{
    public async Task<decimal> GetBalanceAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var debt = await this.Query().AsNoTracking()
            .Where(i => i.AccountOwnerId == customerId)
            .SumAsync(i => i.Debt, cancellationToken);

        var claim = await this.Query().AsNoTracking()
            .Where(i => i.AccountOwnerId == customerId)
            .SumAsync(i => i.Claim, cancellationToken);

        return debt - claim;
    }

    public async Task<decimal> GetBalanceWithAmountAsync(Guid customerId,  decimal amount, CancellationToken cancellationToken)
    {
        var debt = await this.Query().AsNoTracking()
            .Where(i => i.AccountOwnerId == customerId)
            .SumAsync(i => i.Debt, cancellationToken);

        var claim = await this.Query().AsNoTracking()
            .Where(i => i.AccountOwnerId == customerId)
            .SumAsync(i => i.Claim, cancellationToken);

        return debt - claim + amount;
    }

    public IQueryable<AccountingTransaction> GetAll(bool asNoTracking = true)
    {
        if (asNoTracking)
        {
            return this.BuildQuery(include: null, withDeleted: false, enableTracking: false);
        }

        return this.BuildQuery(include: null, withDeleted: false, enableTracking: true);
    }

    public IQueryable<AccountingTransaction> GetByCustomerId(Guid customerId, bool asNoTracking = true)
    {
        if (asNoTracking)
        {
            return this.BuildQuery(include: null, withDeleted: false, enableTracking: false)
                .Where(i => i.AccountOwnerId == customerId);
        }

        return this.BuildQuery(include: null, withDeleted: false, enableTracking: true)
             .Where(i => i.AccountOwnerId == customerId);
    }

    public async Task<AccountingTransaction?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        return await this.GetAsync(e => e.Id == id, enableTracking: !asNoTracking, cancellationToken: cancellationToken);
    }
}
