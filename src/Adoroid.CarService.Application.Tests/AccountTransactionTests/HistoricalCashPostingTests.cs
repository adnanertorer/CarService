using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Persistence;
using Adoroid.CarService.Persistence.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Adoroid.CarService.Application.Tests.AccountTransactionTests;

public class HistoricalCashPostingTests
{
    [Fact]
    public async Task PurchasePostingPreservesStockAndRejectsAnotherPayment()
    {
        var user = new CurrentUser(new HttpContextAccessor());
        var tenantId = Guid.NewGuid();
        Assert.True(user.TrySetRequestTenant(tenantId));
        await using var db = CreateContext(user);
        var account = CreateCashAccount(tenantId);
        var item = new StockItem { Id = Guid.NewGuid(), Name = "Yağ", Unit = "litre", Quantity = 7 };
        item.AssignTenant(tenantId);
        var date = new DateOnly(2025, 12, 10);
        var purchase = new StockPurchase
        {
            Id = Guid.NewGuid(), StockItemId = item.Id, SupplierId = Guid.NewGuid(), PackageLitres = 5,
            PackageCount = 2, PackagePrice = 150m, RemainingLitres = 7, InvoiceDate = date,
            InvoiceItemName = "Yağ", InvoiceSupplierName = "Tedarikçi"
        };
        purchase.AssignTenant(tenantId);
        db.AddRange(account, item, purchase);
        await db.SaveChangesAsync();

        var repository = new StockRepository(db, user, user);
        var input = new HistoricalPurchasePaymentInput(Guid.NewGuid(), account.Id, date, null);
        Assert.Null(await repository.PostHistoricalPurchasePaymentAsync(purchase.Id, input, default));
        Assert.Null(await repository.PostHistoricalPurchasePaymentAsync(purchase.Id, input, default));
        Assert.NotNull(await repository.PostHistoricalPurchasePaymentAsync(purchase.Id, input with { RequestId = Guid.NewGuid() }, default));

        var cashEntry = Assert.Single(await db.CashEntries.ToListAsync());
        Assert.Equal(300m, cashEntry.Amount);
        Assert.Equal(CashEntryKind.StockPurchase, cashEntry.Kind);
        Assert.Equal(date, ReportingPeriod.BusinessDate(cashEntry.OccurredAt));
        Assert.Equal(7, await db.StockItems.Select(stock => stock.Quantity).SingleAsync());
        Assert.Equal(7, await db.StockPurchases.Select(lot => lot.RemainingLitres).SingleAsync());
        var invoice = await repository.GetPurchaseInvoiceAsync(purchase.Id, default);
        Assert.NotNull(invoice);
        Assert.Equal(10, invoice.Quantity);
        Assert.Equal(300, invoice.Total);
    }

    [Fact]
    public async Task MatchingAnExistingServicePaymentDoesNotCreateAnotherAccountingTransaction()
    {
        var user = new CurrentUser(new HttpContextAccessor());
        var tenantId = Guid.NewGuid();
        Assert.True(user.TrySetRequestTenant(tenantId));
        await using var db = CreateContext(user);
        var account = CreateCashAccount(tenantId);
        var date = new DateOnly(2025, 12, 10);
        var service = new MainService { Id = Guid.NewGuid(), Cost = 450, ServiceStatus = (int)MainServiceStatusEnum.Done };
        service.AssignTenant(tenantId);
        var charge = new AccountingTransaction
        {
            Id = Guid.NewGuid(), AccountOwnerId = Guid.NewGuid(), AccountOwnerType = (int)AccountOwnerTypeEnum.Customer,
            TransactionDate = ReportingPeriod.StartOfDay(date)!.Value.UtcDateTime, MainServiceId = service.Id,
            TransactionType = (int)TransactionTypeEnum.Payable, Debt = 450m
        };
        charge.AssignTenant(tenantId);
        var claim = new AccountingTransaction
        {
            Id = Guid.NewGuid(), AccountOwnerId = charge.AccountOwnerId, AccountOwnerType = charge.AccountOwnerType,
            TransactionDate = charge.TransactionDate, TransactionType = (int)TransactionTypeEnum.Receivable, Claim = 150m
        };
        claim.AssignTenant(tenantId);
        db.AddRange(account, service, charge, claim);
        await db.SaveChangesAsync();

        var repository = new CashAccountRepository(db, user, user);
        var before = await repository.GetCollectionAsync(service.Id, default);
        Assert.NotNull(before);
        Assert.Equal(claim.Id, Assert.Single(before.ExistingPayments).Id);

        var input = new ServiceCollectionInput(account.Id, Guid.NewGuid(), claim.Claim, "Eski tahsilat", date, claim.Id);
        Assert.Null(await repository.CollectAsync(service.Id, input, default));
        Assert.Null(await repository.CollectAsync(service.Id, input, default));
        Assert.NotNull(await repository.CollectAsync(service.Id, input with { RequestId = Guid.NewGuid() }, default));

        Assert.Equal(2, await db.AccountingTransactions.CountAsync());
        var cashEntry = Assert.Single(await db.CashEntries.ToListAsync());
        Assert.Equal(claim.Id, cashEntry.AccountingTransactionId);
        Assert.Equal(claim.TransactionDate, cashEntry.OccurredAt.UtcDateTime);
        var after = await repository.GetCollectionAsync(service.Id, default);
        Assert.NotNull(after);
        Assert.Equal(300m, after.Due);
        Assert.Empty(after.ExistingPayments);
    }

    private static CarServiceDbContext CreateContext(CurrentUser user) =>
        new(new DbContextOptionsBuilder<CarServiceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options, user);

    private static CashAccount CreateCashAccount(Guid tenantId)
    {
        var account = new CashAccount { Id = Guid.NewGuid(), Name = "Kasa", NormalizedName = "KASA", Type = CashAccountType.Cash };
        account.AssignTenant(tenantId);
        return account;
    }
}
