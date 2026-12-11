using Adoroid.CarService.Domain.Entities;

namespace Adoroid.CarService.Application.Features.CashAccounts;

public interface ICashAccountRepository
{
    Task<List<CashAccountDto>> ListAccountsAsync(CancellationToken ct);
    Task<CashAccountDto?> CreateAccountAsync(string name, CashAccountType type, CancellationToken ct);
    Task<CashDepositResult> DepositAsync(Guid accountId, Guid requestId, decimal amount, string description, CancellationToken ct);
    Task<CashStatement?> ReadStatementAsync(Guid? accountId, DateTimeOffset? from, DateTimeOffset? until, int page, CancellationToken ct);
}

public sealed record CashAccountDto(Guid Id, string Name, CashAccountType Type, decimal Balance);
public sealed record CashEntryDto(Guid Id, Guid CashAccountId, string AccountName, decimal Amount, string Description, DateTimeOffset OccurredAt);
public sealed record CashReportRow(Guid CashAccountId, string AccountName, CashAccountType Type, decimal OpeningBalance,
    decimal Deposits, decimal ClosingBalance, int EntryCount);
public sealed record CashStatement(List<CashReportRow> Accounts, List<CashEntryDto> Entries, bool HasMore);
public enum CashDepositResult { Saved, MissingAccount, RequestConflict }
