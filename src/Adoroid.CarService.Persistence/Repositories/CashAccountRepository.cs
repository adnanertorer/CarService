using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using System.Data;
using System.Globalization;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.CashAccounts.Abstracts;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public sealed class CashAccountRepository(CarServiceDbContext dbContext, ICurrentTenantProvider<Guid> tenant,
    ICurrentUserProvider<Guid> actor) :
    TenantRepositoryBase<CashAccount, Guid, CarServiceDbContext, Guid>(dbContext, actor, tenant, dbContext.UsesSaveChangesAudit),
    ICashAccountRepository
{
    private const int PageSize = 25;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public Task<List<CashAccountDto>> ListAccountsAsync(CancellationToken ct) =>
        BuildQuery(include: null, withDeleted: false, enableTracking: false).OrderBy(account => account.Name)
            .Select(account => new CashAccountDto(account.Id, account.Name, account.Type,
                account.Entries.Sum(entry => entry.Kind == CashEntryKind.StockPurchase ? -entry.Amount : entry.Amount),
                account.Entries.OrderBy(entry => entry.CreatedAt).ThenBy(entry => entry.Id)
                    .Select(entry => entry.Kind == CashEntryKind.Deposit ? (decimal?)entry.Amount : null).FirstOrDefault(),
                account.Entries.Any())).ToListAsync(ct);

    public async Task<CashAccountDto?> CreateAccountAsync(string name, CashAccountType type, CancellationToken ct)
    {
        var account = new CashAccount { Id = Guid.NewGuid(), Name = name, NormalizedName = name.ToUpper(Turkish), Type = type };
        await AddAsync(account, ct);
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
        if (!await Query().AnyAsync(account => account.Id == accountId, ct))
            return CashDepositResult.MissingAccount;

        var previous = await FindByRequestIdAsync(requestId, ct);
        if (previous is not null)
            return MatchDeposit(previous, accountId, amount, description);

        var entry = new CashEntry
        {
            Id = Guid.NewGuid(), CashAccountId = accountId, RequestId = requestId,
            Amount = amount, OccurredAt = DateTimeOffset.UtcNow, Description = description
        };
        entry.AssignTenant(RequireTenant());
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
        var accounts = BuildQuery(include: null, withDeleted: false, enableTracking: false);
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
                Opening = account.Entries.Where(entry => from.HasValue && entry.OccurredAt < from)
                    .Sum(entry => entry.Kind == CashEntryKind.StockPurchase ? -entry.Amount : entry.Amount),
                Inflows = account.Entries.Where(entry => entry.Kind == CashEntryKind.Deposit && (!from.HasValue || entry.OccurredAt >= from) &&
                    (!until.HasValue || entry.OccurredAt < until)).Sum(entry => entry.Amount),
                ServiceIncome = account.Entries.Where(entry => entry.Kind == CashEntryKind.ServicePayment &&
                    (!from.HasValue || entry.OccurredAt >= from) && (!until.HasValue || entry.OccurredAt < until)).Sum(entry => entry.Amount),
                Expenses = account.Entries.Where(entry => entry.Kind == CashEntryKind.StockPurchase &&
                    (!from.HasValue || entry.OccurredAt >= from) && (!until.HasValue || entry.OccurredAt < until)).Sum(entry => entry.Amount),
                SupplierRefunds = account.Entries.Where(entry => entry.Kind == CashEntryKind.StockReturnRefund &&
                    (!from.HasValue || entry.OccurredAt >= from) && (!until.HasValue || entry.OccurredAt < until)).Sum(entry => entry.Amount),
                Count = account.Entries.Count(entry => (!from.HasValue || entry.OccurredAt >= from) &&
                    (!until.HasValue || entry.OccurredAt < until)),
                FirstEntry = account.Entries.OrderBy(entry => entry.CreatedAt).ThenBy(entry => entry.Id)
                    .Select(entry => new { entry.Id, entry.Amount, entry.OccurredAt, entry.Kind }).FirstOrDefault()
            }).ToListAsync(ct);

        if (accountId.HasValue && totals.Count == 0)
            return null;

        var report = totals.Select(account =>
        {
            var openingEntry = account.FirstEntry is { Kind: CashEntryKind.Deposit } first &&
                (!from.HasValue || first.OccurredAt >= from) &&
                (!until.HasValue || first.OccurredAt < until) ? first.Amount : 0m;

            return new CashReportRow(account.Id, account.Name, account.Type, account.Opening, openingEntry,
                account.Inflows - openingEntry, account.Opening + account.Inflows + account.ServiceIncome + account.SupplierRefunds - account.Expenses,
                account.Count, account.Expenses, account.ServiceIncome, account.SupplierRefunds);
        }).ToList();
        var openingEntryIds = totals.Where(account => account.FirstEntry?.Kind == CashEntryKind.Deposit)
            .Select(account => account.FirstEntry!.Id).ToHashSet();

        if (from.HasValue)
            entries = entries.Where(entry => entry.OccurredAt >= from);
        if (until.HasValue)
            entries = entries.Where(entry => entry.OccurredAt < until);

        var pageEntries = await entries.OrderByDescending(entry => entry.OccurredAt).ThenByDescending(entry => entry.Id)
            .Skip((page - 1) * PageSize).Take(PageSize + 1)
            .Select(entry => new { entry.Id, entry.CashAccountId, AccountName = entry.CashAccount.Name,
                entry.Amount, entry.Description, entry.OccurredAt, entry.Kind }).ToListAsync(ct);
        var hasMore = pageEntries.Count > PageSize;
        if (hasMore)
            pageEntries.RemoveAt(PageSize);

        await transaction.CommitAsync(ct);
        var movements = pageEntries.Select(entry => new CashEntryDto(entry.Id, entry.CashAccountId, entry.AccountName,
            entry.Amount, entry.Description, entry.OccurredAt, openingEntryIds.Contains(entry.Id), entry.Kind)).ToList();
        return new CashStatement(report, movements, hasMore);
    }

    public async Task<ServiceCollectionDto?> GetCollectionAsync(Guid serviceId, CancellationToken ct)
    {
        var service = await dbContext.MainServices.AsNoTracking().SingleOrDefaultAsync(item => item.Id == serviceId, ct);
        if (service is null)
            return null;
        var collected = await dbContext.CashEntries.Where(entry => entry.MainServiceId == serviceId &&
            entry.Kind == CashEntryKind.ServicePayment).SumAsync(entry => entry.Amount, ct);
        var due = Math.Max(0, service.Cost - collected);
        var canCollect = service.ServiceStatus == (int)MainServiceStatusEnum.Done && due > 0;
        var charge = canCollect ? await FindServiceChargeAsync(serviceId, ct) : null;
        List<ExistingServicePaymentDto> existingPayments = charge is null ? [] :
            await FindUnlinkedPayments(charge, due).OrderByDescending(entry => entry.TransactionDate).ThenBy(entry => entry.Id)
                .Select(entry => new ExistingServicePaymentDto(entry.Id, entry.Claim, entry.TransactionDate, entry.Description))
                .ToListAsync(ct);
        return new(due, collected, canCollect, existingPayments);
    }

    public async Task<string?> CollectAsync(Guid serviceId, ServiceCollectionInput input, CancellationToken ct)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var existing = await FindByRequestIdAsync(input.RequestId, ct);
        if (existing is not null)
            return existing.Kind == CashEntryKind.ServicePayment && existing.MainServiceId == serviceId &&
                existing.CashAccountId == input.CashAccountId && existing.Amount == input.Amount && existing.Description == input.Description &&
                (!input.PaymentDate.HasValue || ReportingPeriod.BusinessDate(existing.OccurredAt) == input.PaymentDate) &&
                (!input.ExistingTransactionId.HasValue || existing.AccountingTransactionId == input.ExistingTransactionId)
                ? null : BusinessExceptionMessages.CollectionRequestConflict;

        var service = await dbContext.MainServices.SingleOrDefaultAsync(item => item.Id == serviceId, ct);
        if (service?.ServiceStatus != (int)MainServiceStatusEnum.Done)
            return BusinessExceptionMessages.ServiceMustBeCompleted;

        if (!await Query().AnyAsync(account => account.Id == input.CashAccountId, ct))
            return BusinessExceptionMessages.CashAccountNotFound;

        var collected = await dbContext.CashEntries.Where(entry => entry.MainServiceId == serviceId &&
            entry.Kind == CashEntryKind.ServicePayment).SumAsync(entry => entry.Amount, ct);
        if (input.Amount > service.Cost - collected)
            return BusinessExceptionMessages.CollectionExceedsDue;

        var charge = await FindServiceChargeAsync(serviceId, ct);
        if (charge is null)
            return BusinessExceptionMessages.ServiceChargeNotFound;

        var occurredAt = ReportingPeriod.StartOfDay(input.PaymentDate) ?? DateTimeOffset.UtcNow;
        AccountingTransaction accountEntry;
        if (input.ExistingTransactionId.HasValue)
        {
            var previousPayment = await FindUnlinkedPayments(charge, service.Cost - collected)
                .SingleOrDefaultAsync(entry => entry.Id == input.ExistingTransactionId && entry.Claim == input.Amount, ct);
            if (previousPayment is null || (input.PaymentDate.HasValue &&
                ReportingPeriod.BusinessDate(new DateTimeOffset(previousPayment.TransactionDate, TimeSpan.Zero)) != input.PaymentDate))
                return BusinessExceptionMessages.ExistingPaymentNotAvailable;

            accountEntry = previousPayment;
            occurredAt = new DateTimeOffset(previousPayment.TransactionDate, TimeSpan.Zero);
        }
        else
        {
            var balance = await dbContext.AccountingTransactions.Where(entry => entry.AccountOwnerId == charge.AccountOwnerId &&
                    entry.AccountOwnerType == charge.AccountOwnerType).SumAsync(entry => entry.Debt - entry.Claim, ct);
            accountEntry = new AccountingTransaction
            {
                Id = Guid.NewGuid(), AccountOwnerId = charge.AccountOwnerId, AccountOwnerType = charge.AccountOwnerType,
                Claim = input.Amount, Balance = balance - input.Amount, TransactionDate = occurredAt.UtcDateTime,
                Description = input.Description, TransactionType = (int)TransactionTypeEnum.Receivable, MainServiceId = serviceId
            };
            accountEntry.AssignTenant(RequireTenant());
            dbContext.AccountingTransactions.Add(accountEntry);
        }

        var receipt = new CashEntry
        {
            Id = Guid.NewGuid(), RequestId = input.RequestId, CashAccountId = input.CashAccountId,
            Amount = input.Amount, Description = input.Description!, OccurredAt = occurredAt,
            Kind = CashEntryKind.ServicePayment, MainServiceId = serviceId, AccountingTransactionId = accountEntry.Id
        };
        receipt.AssignTenant(RequireTenant());
        dbContext.CashEntries.Add(receipt);
        service.MarkAsUpdated(actor.UserId);

        try
        {
            await dbContext.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return BusinessExceptionMessages.ServiceChanged;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.UniqueViolation })
        {
            return BusinessExceptionMessages.CollectionChanged;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            return BusinessExceptionMessages.CollectionChanged;
        }
    }

    private Task<AccountingTransaction?> FindServiceChargeAsync(Guid serviceId, CancellationToken ct) =>
        dbContext.AccountingTransactions.AsNoTracking().Where(entry => entry.MainServiceId == serviceId &&
            entry.TransactionType == (int)TransactionTypeEnum.Payable)
            .OrderBy(entry => entry.TransactionDate).ThenBy(entry => entry.Id).FirstOrDefaultAsync(ct);

    private IQueryable<AccountingTransaction> FindUnlinkedPayments(AccountingTransaction charge, decimal due) =>
        dbContext.AccountingTransactions.AsNoTracking().Where(entry =>
            entry.AccountOwnerId == charge.AccountOwnerId && entry.AccountOwnerType == charge.AccountOwnerType &&
            entry.TransactionType == (int)TransactionTypeEnum.Receivable && entry.MainServiceId == null &&
            entry.Claim > 0 && entry.Claim <= due &&
            !dbContext.CashEntries.Any(receipt => receipt.AccountingTransactionId == entry.Id) &&
            !dbContext.AccountingTransactions.Any(adjustment => adjustment.AdjustedTransactionId == entry.Id));

    private Task<CashEntry?> FindByRequestIdAsync(Guid requestId, CancellationToken ct) =>
        dbContext.CashEntries.AsNoTracking().SingleOrDefaultAsync(entry => entry.RequestId == requestId, ct);

    private static CashDepositResult MatchDeposit(CashEntry entry, Guid accountId, decimal amount, string description) =>
        entry.Kind == CashEntryKind.Deposit && entry.CashAccountId == accountId && entry.Amount == amount && entry.Description == description
            ? CashDepositResult.Saved : CashDepositResult.RequestConflict;

    private static bool IsUniqueConflict(DbUpdateException exception, string index) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres &&
        postgres.ConstraintName == index;
}
