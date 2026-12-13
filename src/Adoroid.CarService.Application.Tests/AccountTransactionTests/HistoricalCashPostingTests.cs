using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Application.Features.Stock.Commands.ReceiveStockPurchase;
using Adoroid.CarService.Application.Features.Stock.Commands.ReceiveStockPurchase.Validators;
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
    public async Task PieceCartonPurchaseAddsIndividualItemsAndChargesPerCarton()
    {
        var user = new CurrentUser(new HttpContextAccessor());
        var tenantId = Guid.NewGuid();
        Assert.True(user.TrySetRequestTenant(tenantId));
        await using var db = CreateContext(user);
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "Tedarikçi", ContactName = "Yetkili", PhoneNumber = "5550000000" };
        var item = new StockItem { Id = Guid.NewGuid(), Name = "Yağ filtresi", Unit = "adet", IsSellable = true };
        var account = CreateCashAccount(tenantId);
        supplier.AssignTenant(tenantId);
        item.AssignTenant(tenantId);
        db.AddRange(supplier, item, account);
        await db.SaveChangesAsync();

        var stock = new StockRepository(db, user, user);
        var input = new StockPurchaseInput(Guid.NewGuid(), supplier.Id, 1m, 20, 500m, account.Id, null,
            VatRate: StockPurchaseVatRate.TwentyPercent, VatAmount: 200m, SaleUnitPrice: 90m, BoxesPerCarton: 10);

        Assert.NotNull(await stock.ReceivePackagesAsync(item.Id, input with { PackageLitres = 2m }, default));
        Assert.Null(await stock.ReceivePackagesAsync(item.Id, input, default));
        Assert.Equal(20m, item.Quantity);
        Assert.Equal(90m, item.SaleUnitPrice);
        Assert.Equal(1200m, await db.CashEntries.Select(entry => entry.Amount).SingleAsync());
        var invoice = await stock.GetPurchaseInvoiceAsync(input.RequestId, default);
        Assert.NotNull(invoice);
        Assert.Equal("adet", invoice.Unit);
        Assert.Equal(20m, invoice.Quantity);
        Assert.Equal(10, invoice.BoxesPerCarton);
        Assert.Equal(1000m, invoice.NetAmount);
        Assert.Equal(1200m, invoice.Total);
    }

    [Fact]
    public async Task PartialStockReturnsUseOriginalPurchaseAmountsAndDeductOnlyOnce()
    {
        var user = new CurrentUser(new HttpContextAccessor());
        var tenantId = Guid.NewGuid();
        Assert.True(user.TrySetRequestTenant(tenantId));
        await using var db = CreateContext(user);
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "Tedarikçi", ContactName = "Yetkili", PhoneNumber = "5550000000" };
        var item = new StockItem { Id = Guid.NewGuid(), Name = "Filtre", Unit = "adet" };
        var account = CreateCashAccount(tenantId);
        supplier.AssignTenant(tenantId);
        item.AssignTenant(tenantId);
        db.AddRange(supplier, item, account);
        await db.SaveChangesAsync();

        var stock = new StockRepository(db, user, user);
        var purchase = new StockPurchaseInput(Guid.NewGuid(), supplier.Id, 3, 1, 10m, account.Id, null,
            VatRate: StockPurchaseVatRate.TwentyPercent);
        Assert.Null(await stock.ReceivePackagesAsync(item.Id, purchase, default));

        var first = new StockReturnInput(Guid.NewGuid(), 1m, "Hasarlı");
        Assert.Null(await stock.ReturnPurchaseAsync(purchase.RequestId, first, default));
        Assert.Null(await stock.ReturnPurchaseAsync(purchase.RequestId, first, default));
        Assert.Equal(2m, item.Quantity);
        Assert.NotNull(await stock.ReturnPurchaseAsync(purchase.RequestId, new(Guid.NewGuid(), 3m, null), default));
        Assert.NotNull(await stock.ReturnPurchaseAsync(purchase.RequestId, new(Guid.NewGuid(), 0.5m, null), default));

        var last = new StockReturnInput(Guid.NewGuid(), 2m, null);
        Assert.Null(await stock.ReturnPurchaseAsync(purchase.RequestId, last, default));
        Assert.Equal(0m, item.Quantity);
        Assert.Equal(0m, await db.StockPurchases.Select(entry => entry.RemainingLitres).SingleAsync());

        var returns = await stock.ListReturnsAsync(purchase.RequestId, default);
        Assert.Equal(2, returns.Count);
        Assert.Equal(10m, returns.Sum(entry => entry.NetAmount));
        Assert.Equal(2m, returns.Sum(entry => entry.VatAmount));
        var invoice = await stock.GetReturnInvoiceAsync(purchase.RequestId, last.RequestId, default);
        Assert.NotNull(invoice);
        Assert.Equal(6.67m, invoice.Return.NetAmount);
        Assert.Equal(1.33m, invoice.Return.VatAmount);
        Assert.Equal(12m, await db.CashEntries.Select(entry => entry.Amount).SingleAsync());

        var refund = new StockReturnRefundInput(Guid.NewGuid(), account.Id);
        Assert.Null(await stock.RefundPurchaseReturnAsync(purchase.RequestId, last.RequestId, refund, default));
        Assert.Null(await stock.RefundPurchaseReturnAsync(purchase.RequestId, last.RequestId, refund, default));
        Assert.NotNull(await stock.RefundPurchaseReturnAsync(purchase.RequestId, last.RequestId,
            refund with { RequestId = Guid.NewGuid() }, default));
        Assert.Equal(0m, item.Quantity);
        var cashRefund = await db.CashEntries.SingleAsync(entry => entry.Kind == CashEntryKind.StockReturnRefund);
        Assert.Equal(8m, cashRefund.Amount);
        Assert.Equal(last.RequestId, cashRefund.StockReturnId);
        Assert.Equal(-4m, Assert.Single(await new CashAccountRepository(db, user, user).ListAccountsAsync(default)).Balance);

        var ledger = await db.AccountingTransactions.ToListAsync();
        Assert.All(ledger, entry =>
        {
            Assert.Equal((int)AccountOwnerTypeEnum.Supplier, entry.AccountOwnerType);
            Assert.Equal(supplier.Id, entry.AccountOwnerId);
        });
        var charge = Assert.Single(ledger, entry => entry.TransactionType == (int)SupplierMovementKind.Purchase);
        Assert.Equal($"MAL-{purchase.RequestId:N}", charge.ReferenceNumber);
        Assert.Equal(12m, charge.Claim);
        var supplierPayment = Assert.Single(ledger, entry => entry.TransactionType == (int)SupplierMovementKind.Payment);
        Assert.Equal(charge.ReferenceNumber, supplierPayment.ReferenceNumber);
        Assert.Equal(12m, supplierPayment.Debt);
        var refundMovement = Assert.Single(ledger, entry => entry.Id == cashRefund.AccountingTransactionId);
        Assert.Equal($"IADE-{last.RequestId:N}", refundMovement.ReferenceNumber);
        Assert.Equal(4m, refundMovement.Balance);
        Assert.Equal(2, ledger.Count(entry => entry.TransactionType == (int)SupplierMovementKind.Return));
    }

    [Fact]
    public async Task CartonPurchaseChargesPerCartonAndConsumesCentilitresFromLitreStock()
    {
        var user = new CurrentUser(new HttpContextAccessor());
        var tenantId = Guid.NewGuid();
        Assert.True(user.TrySetRequestTenant(tenantId));
        await using var db = CreateContext(user);
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "Tedarikçi", ContactName = "Yetkili", PhoneNumber = "5550000000" };
        var item = new StockItem { Id = Guid.NewGuid(), Name = "Yağ", Unit = "litre", IsSellable = true };
        var service = new SubService { Id = Guid.NewGuid(), Operation = "Yağ değişimi" };
        var account = CreateCashAccount(tenantId);
        supplier.AssignTenant(tenantId);
        item.AssignTenant(tenantId);
        service.AssignTenant(tenantId);
        db.AddRange(supplier, item, service, account);
        await db.SaveChangesAsync();
        var repository = new StockRepository(db, user, user);
        var input = new StockPurchaseInput(Guid.NewGuid(), supplier.Id, 5, 10, 1000m, account.Id, null,
            VatRate: StockPurchaseVatRate.TwentyPercent, VatAmount: 200m, SaleUnitPrice: 30m, BoxesPerCarton: 10);
        var validator = new ReceiveStockPurchaseCommandValidator();
        Assert.True(validator.Validate(new ReceiveStockPurchaseCommand(item.Id, input)).IsValid);
        Assert.False(validator.Validate(new ReceiveStockPurchaseCommand(item.Id, input with { PackageCount = 11 })).IsValid);

        Assert.Null(await repository.ReceivePackagesAsync(item.Id, input, default));
        Assert.Equal(50m, item.Quantity);
        Assert.Equal(1200m, await db.CashEntries.Select(entry => entry.Amount).SingleAsync());
        var invoice = await repository.GetPurchaseInvoiceAsync(input.RequestId, default);
        Assert.NotNull(invoice);
        Assert.Equal(10, invoice.BoxesPerCarton);
        Assert.Equal(1000m, invoice.NetAmount);
        Assert.Equal(1200m, invoice.Total);

        var amount = StockUnits.ToStockQuantity(item.Unit, "cl", 25m);
        Assert.Equal(0.25m, amount);
        Assert.Equal(amount, StockUnits.ToStockQuantity(item.Unit, "ml", 250m));
        Assert.Equal(0.001m, StockUnits.ToStockQuantity(item.Unit, "ml", 1m));
        Assert.Null(StockUnits.ToStockQuantity(item.Unit, "ml", 0.1m));
        Assert.Equal(0.001m, StockUnits.ToStockQuantity(item.Unit, "cl", 0.1m));
        Assert.Null(StockUnits.ToStockQuantity(item.Unit, "cl", 0.01m));
        Assert.Null(StockUnits.ToStockQuantity("kg", "cl", 25m));
        var usage = await repository.AdjustUsageAsync(service.Id, item.Id, amount!.Value, false, default);
        Assert.Null(usage.Error);
        Assert.Equal(5m, usage.PurchaseCost);
        Assert.Equal(49.75m, item.Quantity);
        Assert.Equal(49.75m, (await db.StockPurchases.SingleAsync()).RemainingLitres);
    }

    [Fact]
    public async Task SellableItemReceivesStockAndPriceOnlyFromPurchases()
    {
        var user = new CurrentUser(new HttpContextAccessor());
        var tenantId = Guid.NewGuid();
        Assert.True(user.TrySetRequestTenant(tenantId));
        await using var db = CreateContext(user);
        var category = new StockCategory { Id = Guid.NewGuid(), Name = "Filtre", NormalizedName = "FİLTRE" };
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "Tedarikçi", ContactName = "Yetkili", PhoneNumber = "5550000000" };
        category.AssignTenant(tenantId);
        supplier.AssignTenant(tenantId);
        db.AddRange(category, supplier);
        await db.SaveChangesAsync();
        var repository = new StockRepository(db, user, user);
        var card = new StockItemInput(category.Id, "Yağ filtresi", null, null, "adet", null, null, IsSellable: true);

        Assert.Equal(StockSaveResult.PackageStock, await repository.SaveItemAsync(null, card with { Quantity = 1 }, default));
        Assert.Equal(StockSaveResult.Saved, await repository.SaveItemAsync(null, card, default));
        var item = await db.StockItems.SingleAsync();
        Assert.True(item.IsSellable);
        Assert.Equal(0, item.Quantity);
        Assert.Null(item.SaleUnitPrice);
        Assert.Null(await repository.GetSellableItemAsync(item.Id, default));

        var firstPurchase = new StockPurchaseInput(Guid.NewGuid(), supplier.Id, 4, 1, 0, Guid.Empty, null, SaleUnitPrice: 25m);
        Assert.NotNull(await repository.ReceivePackagesAsync(item.Id, firstPurchase with { SaleUnitPrice = null }, default));
        Assert.Null(await repository.ReceivePackagesAsync(item.Id, firstPurchase, default));
        Assert.Null(await repository.ReceivePackagesAsync(item.Id,
            firstPurchase with { RequestId = Guid.NewGuid(), PackageLitres = 2, SaleUnitPrice = 30m }, default));
        Assert.Null(await repository.ReceivePackagesAsync(item.Id, firstPurchase, default));
        Assert.NotNull(await repository.ReceivePackagesAsync(item.Id, firstPurchase with { SaleUnitPrice = 26m }, default));

        Assert.Equal(6, item.Quantity);
        Assert.Equal(30, (await repository.GetSellableItemAsync(item.Id, default))?.SaleUnitPrice);
        Assert.Equal(25m, await db.StockPurchases.Where(entry => entry.Id == firstPurchase.RequestId).Select(entry => entry.SaleUnitPrice).SingleAsync());
        Assert.Equal(StockSaveResult.Saved, await repository.SaveItemAsync(item.Id, card with { Version = item.Version, IsSellable = false }, default));
        Assert.Equal(6, item.Quantity);
        Assert.Equal(30, item.SaleUnitPrice);
        Assert.Null(await repository.GetSellableItemAsync(item.Id, default));
    }

    [Fact]
    public async Task FirstPurchaseTransfersExistingStockWithItsOwnOpeningValuation()
    {
        var user = new CurrentUser(new HttpContextAccessor());
        var tenantId = Guid.NewGuid();
        Assert.True(user.TrySetRequestTenant(tenantId));
        await using var db = CreateContext(user);
        var item = new StockItem { Id = Guid.NewGuid(), Name = "Filtre", Unit = "adet", Quantity = 3 };
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "Yeni", ContactName = "Yetkili", PhoneNumber = "5550000000" };
        var openingSupplier = new Supplier { Id = Guid.NewGuid(), Name = "Eski", ContactName = "Yetkili", PhoneNumber = "5550000001" };
        item.AssignTenant(tenantId);
        supplier.AssignTenant(tenantId);
        openingSupplier.AssignTenant(tenantId);
        db.AddRange(item, supplier, openingSupplier);
        await db.SaveChangesAsync();
        var repository = new StockRepository(db, user, user);
        var input = new StockPurchaseInput(Guid.NewGuid(), supplier.Id, 2, 1, 0, Guid.Empty, null,
            OpeningStockSupplierId: openingSupplier.Id, OpeningStockUnitPrice: 10m);

        Assert.Null(await repository.ReceivePackagesAsync(item.Id, input, default));
        Assert.Equal(5, item.Quantity);
        var opening = await db.StockPurchases.SingleAsync(purchase => purchase.OpeningBalance);
        Assert.Equal(openingSupplier.Id, opening.SupplierId);
        Assert.Equal(3m, opening.RemainingLitres);
        Assert.Equal(30m, opening.PackagePrice);
    }

    [Theory]
    [InlineData(20, true, 6000, 10000, 2000, 12000)]
    [InlineData(20, false, 6000, 12000, 2400, 14400)]
    [InlineData(10, true, 5500, 10000, 1000, 11000)]
    [InlineData(1, false, 5000, 10000, 100, 10100)]
    public async Task PurchaseVatIsReflectedInInvoiceAndCash(int rate, bool included, int priceInCents,
        int expectedNetInCents, int expectedVatInCents, int expectedTotalInCents)
    {
        var user = new CurrentUser(new HttpContextAccessor());
        var tenantId = Guid.NewGuid();
        Assert.True(user.TrySetRequestTenant(tenantId));
        await using var db = CreateContext(user);
        var account = CreateCashAccount(tenantId);
        var item = new StockItem { Id = Guid.NewGuid(), Name = "Yağ", Unit = "litre", TracksPackages = true };
        item.AssignTenant(tenantId);
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "Tedarikçi", ContactName = "Yetkili", PhoneNumber = "5550000000" };
        supplier.AssignTenant(tenantId);
        db.AddRange(account, item, supplier);
        await db.SaveChangesAsync();

        var input = new StockPurchaseInput(Guid.NewGuid(), supplier.Id, 5, 2, priceInCents / 100m, account.Id, null,
            VatRate: (StockPurchaseVatRate)rate, VatIncluded: included, VatAmount: expectedVatInCents / 100m);
        var validator = new ReceiveStockPurchaseCommandValidator();
        Assert.True(validator.Validate(new ReceiveStockPurchaseCommand(item.Id, input)).IsValid);
        Assert.False(validator.Validate(new ReceiveStockPurchaseCommand(item.Id, input with { VatAmount = 0.01m })).IsValid);
        Assert.False(validator.Validate(new ReceiveStockPurchaseCommand(item.Id, input with { VatRate = (StockPurchaseVatRate)15 })).IsValid);

        var repository = new StockRepository(db, user, user);
        Assert.Null(await repository.ReceivePackagesAsync(item.Id, input, default));
        var invoice = await repository.GetPurchaseInvoiceAsync(input.RequestId, default);
        Assert.NotNull(invoice);
        Assert.Equal(expectedNetInCents / 100m, invoice.NetAmount);
        Assert.Equal(expectedVatInCents / 100m, invoice.VatAmount);
        Assert.Equal(expectedTotalInCents / 100m, invoice.Total);
        Assert.Equal(invoice.Total, await db.CashEntries.Select(entry => entry.Amount).SingleAsync());
    }

    [Fact]
    public void IncludedVatRoundsTheTaxBaseBeforeSubtracting()
    {
        Assert.Equal(0.20m, StockPurchase.CalculateVatAmount(1.23m, StockPurchaseVatRate.TwentyPercent, true));
    }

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
