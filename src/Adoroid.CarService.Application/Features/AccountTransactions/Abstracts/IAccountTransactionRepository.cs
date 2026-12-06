using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.AccountTransactions.Abstracts;

public interface IAccountTransactionRepository : ITenantRepository<AccountingTransaction, Guid, Guid>,
    IAsyncTenantRepository<AccountingTransaction, Guid, Guid>
{
    Task<decimal> GetBalanceAsync(Guid customerId, CancellationToken cancellationToken);
    Task<AccountingTransaction?> GetByIdAsync(Guid id, bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<decimal> GetBalanceWithAmountAsync(Guid customerId, decimal amount, CancellationToken cancellationToken);
    IQueryable<AccountingTransaction> GetAll(bool asNoTracking = true);
    IQueryable<AccountingTransaction> GetByCustomerId(Guid customerId, bool asNoTracking = true);
}
