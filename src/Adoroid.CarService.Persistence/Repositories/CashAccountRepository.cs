using System.Data;
using System.Globalization;
using Adoroid.CarService.Application.Features.CashAccounts;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public sealed class CashAccountRepository(CarServiceDbContext dbContext, ICurrentTenantProvider<Guid> tenant) : ICashAccountRepository
{
    private const int PageSize = 25;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public Task<List<CashAccountDto>> ListAccountsAsync(CancellationToken ct) =>
        dbContext.CashAccounts.AsNoTracking().OrderBy(account => account.Name)
            .Select(account => new CashAccountDto(account.Id, account.Name, account.Type,
                account.Entries.Sum(entry => entry.Amount))).ToListAsync(ct);

    public async Task<CashAccountDto?> CreateAccountAsync(string name, CashAccountType type, CancellationToken ct)
    {
        var account = new CashAccount { Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToUpper(Turkish), Type = type };
        account.AssignTenant(tenant.TenantId);
        dbContext.CashAccounts.Add(account);
        try
        {
            await dbContext.SaveChangesAsync(ct);
            return new CashAccountDto(account.Id, account.Name, account.Type, 0);
        }
        catch (DbUpdateException exception) when (IsUniqueConflict(exception, "IX_CashAccounts_TenantId_NormalizedName"))
        {
            dbContext.Entry(account).State = EntityState.Detached;
            return null;
        }
    }

    public async Task<CashDepositResult> DepositAsync(Guid accountId, Guid requestId, decimal amount, string description, CancellationToken ct)
    {
        if (!await dbContext.CashAccounts.AnyAsync(account => account.Id == accountId, ct))
            return CashDepositResult.MissingAccount;

        var previous = await FindByRequestIdAsync(requestId, ct);
        if (previous is not null)
            return MatchDeposit(previous, accountId, amount, description);

        var entry = new CashEntry
        {
            Id = Guid.NewGuid(), CashAccountId = accountId, RequestId = requestId,
            Amount = amount, OccurredAt = DateTimeOffset.UtcNow, Description = description
        };
        entry.AssignTenant(tenant.TenantId);
        dbContext.CashEntries.Add(entry);
        try
        {
            await dbContext.SaveChangesAsync(ct);
            return CashDepositResult.Saved;
        }
        catch (DbUpdateException exception) when (IsUniqueConflict(exception, "IX_CashEntries_TenantId_RequestId"))
        {
            dbContext.Entry(entry).State = EntityState.Detached;
            previous = await FindByRequestIdAsync(requestId, ct);
            return previous is null ? CashDepositResult.RequestConflict : MatchDeposit(previous, accountId, amount, description);
        }
    }

    public async Task<CashStatement?> ReadStatementAsync(Guid? accountId, DateTimeOffset? from, DateTimeOffset? until, int page, CancellationToken ct)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var accounts = dbContext.CashAccounts.AsNoTracking();
        var entries = dbContext.CashEntries.AsNoTracking();
        if (accountId.HasValue)
        {
            accounts = accounts.Where(account => account.Id == accountId);
            entries = entries.Where(entry => entry.CashAccountId == accountId);
        }

        var totals = await accounts.OrderBy(account => account.Name)
            .Select(account => new
            {
                account.Id,
                account.Name,
                account.Type,
                Opening = account.Entries.Where(entry => from.HasValue && entry.OccurredAt < from).Sum(entry => entry.Amount),
                Deposits = account.Entries.Where(entry => (!from.HasValue || entry.OccurredAt >= from) &&
                    (!until.HasValue || entry.OccurredAt < until)).Sum(entry => entry.Amount),
                Count = account.Entries.Count(entry => (!from.HasValue || entry.OccurredAt >= from) &&
                    (!until.HasValue || entry.OccurredAt < until))
            }).ToListAsync(ct);

        if (accountId.HasValue && totals.Count == 0)
            return null;

        var report = totals.Select(account => new CashReportRow(account.Id, account.Name, account.Type,
            account.Opening, account.Deposits, account.Opening + account.Deposits, account.Count)).ToList();

        if (from.HasValue)
            entries = entries.Where(entry => entry.OccurredAt >= from);
        if (until.HasValue)
            entries = entries.Where(entry => entry.OccurredAt < until);

        var pageEntries = await entries.OrderByDescending(entry => entry.OccurredAt).ThenByDescending(entry => entry.Id)
            .Skip((page - 1) * PageSize).Take(PageSize + 1)
            .Select(entry => new CashEntryDto(entry.Id, entry.CashAccountId, entry.CashAccount.Name,
                entry.Amount, entry.Description, entry.OccurredAt)).ToListAsync(ct);
        var hasMore = pageEntries.Count > PageSize;
        if (hasMore)
            pageEntries.RemoveAt(PageSize);

        await transaction.CommitAsync(ct);
        return new CashStatement(report, pageEntries, hasMore);
    }

    private Task<CashEntry?> FindByRequestIdAsync(Guid requestId, CancellationToken ct) =>
        dbContext.CashEntries.AsNoTracking().SingleOrDefaultAsync(entry => entry.RequestId == requestId, ct);

    private static CashDepositResult MatchDeposit(CashEntry entry, Guid accountId, decimal amount, string description) =>
        entry.CashAccountId == accountId && entry.Amount == amount && entry.Description == description
            ? CashDepositResult.Saved : CashDepositResult.RequestConflict;

    private static bool IsUniqueConflict(DbUpdateException exception, string index) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres &&
        postgres.ConstraintName == index;
}
