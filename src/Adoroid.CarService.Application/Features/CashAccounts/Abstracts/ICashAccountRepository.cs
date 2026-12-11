using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.CashAccounts.Abstracts;

public interface ICashAccountRepository : ITenantRepository<CashAccount, Guid, Guid>,
    IAsyncTenantRepository<CashAccount, Guid, Guid>
{
    Task<List<CashAccountDto>> ListAccountsAsync(CancellationToken ct);
    Task<CashAccountDto?> CreateAccountAsync(string name, CashAccountType type, CancellationToken ct);
    Task<CashDepositResult> DepositAsync(Guid accountId, Guid requestId, decimal amount, string description, CancellationToken ct);
    Task<CashStatement?> ReadStatementAsync(Guid? accountId, DateTimeOffset? from, DateTimeOffset? until, int page, CancellationToken ct);
    Task<ServiceCollectionDto?> GetCollectionAsync(Guid serviceId, CancellationToken ct);
    Task<string?> CollectAsync(Guid serviceId, ServiceCollectionInput input, CancellationToken ct);
}

