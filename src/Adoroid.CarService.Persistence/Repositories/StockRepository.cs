using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using Adoroid.CarService.Application.Features.Stock.Abstracts;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Repositories.Tenancy;
using System.Data;

namespace Adoroid.CarService.Persistence.Repositories;

public class StockRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> tenantProvider) :
    TenantRepositoryBase<StockItem, Guid, CarServiceDbContext, Guid>(dbContext, currentUserProvider, tenantProvider, dbContext.UsesSaveChangesAudit),
    IStockRepository
{
    private const int PageSize = 25;
    private const decimal MaxLitres = 999_999_999_999.999m;
    private const decimal MaxAmount = 9_999_999_999_999_999.99m;

    public Task<List<StockCategoryDto>> ListCategoriesAsync(CancellationToken ct) =>
        dbContext.StockCategories.AsNoTracking().OrderBy(category => category.Name)
            .Select(category => new StockCategoryDto(category.Id, category.Name)).ToListAsync(ct);

    public async Task<StockCategorySaveResult> SaveCategoryAsync(Guid? id, string name, CancellationToken ct)
    {
        var category = id.HasValue
            ? await dbContext.StockCategories.SingleOrDefaultAsync(category => category.Id == id, ct)
            : new StockCategory { Id = Guid.NewGuid() };
        if (category is null)
            return StockCategorySaveResult.Missing;

        category.Name = name;
        category.NormalizedName = name.ToUpperInvariant();
        if (!id.HasValue)
        {
            category.AssignTenant(RequireTenant());
            dbContext.StockCategories.Add(category);
        }

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_StockCategories_TenantId_NormalizedName" })
        {
            return StockCategorySaveResult.Duplicate;
        }

        return StockCategorySaveResult.Saved;
    }

    public Task<List<StockSupplierDto>> ListSuppliersAsync(CancellationToken ct) =>
        dbContext.Suppliers.AsNoTracking().OrderBy(supplier => supplier.Name)
            .Select(supplier => new StockSupplierDto(supplier.Id, supplier.Name)).ToListAsync(ct);

    public Task<StockItem?> GetSellableItemAsync(Guid id, CancellationToken ct) =>
        BuildQuery(include: null, withDeleted: false, enableTracking: false).SingleOrDefaultAsync(
            item => item.Id == id && item.IsSellable && item.SaleUnitPrice != null, ct);

    public Task<bool> IsBatchTrackedAsync(Guid id, CancellationToken ct) =>
        Query().AnyAsync(item => item.Id == id && item.TracksPackages, ct);

    public async Task<StockPage> ListItemsAsync(Guid? categoryId, string? search, int page, CancellationToken ct, bool sellableOnly = false)
    {
        var query = BuildQuery(include: null, withDeleted: false, enableTracking: false);
        if (categoryId.HasValue)
            query = query.Where(item => item.CategoryId == categoryId);
        if (sellableOnly)
            query = query.Where(item => item.IsSellable && item.SaleUnitPrice != null);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLowerInvariant();
            query = query.Where(item => item.Name.ToLower().Contains(term)
                || (item.Code != null && item.Code.ToLower().Contains(term))
                || (item.Brand != null && item.Brand.ToLower().Contains(term)));
        }

        var results = await query.OrderBy(item => item.Name).ThenBy(item => item.Id)
            .Skip((page - 1) * PageSize).Take(PageSize + 1)
            .Select(item => new StockItemDto(item.Id, item.CategoryId, item.Name, item.Code, item.Brand,
                item.Unit, item.Quantity, item.Version, item.SupplierId,
                item.Supplier == null ? null : item.Supplier.Name, item.PurchaseUnitPrice,
                item.IsSellable, item.SaleUnitPrice, item.TracksPackages)).ToListAsync(ct);
        var hasMore = results.Count > PageSize;
        if (hasMore)
            results.RemoveAt(PageSize);

        return new StockPage(results, hasMore);
    }

    public Task<List<StockPurchaseDto>> ListPurchasesAsync(Guid stockItemId, CancellationToken ct) =>
        dbContext.StockPurchases.AsNoTracking().Where(purchase => purchase.StockItemId == stockItemId)
            .OrderByDescending(purchase => purchase.CreatedAt).ThenByDescending(purchase => purchase.Id)
            .Select(purchase => new StockPurchaseDto(purchase.Id, dbContext.Suppliers
                    .Where(supplier => supplier.Id == purchase.SupplierId).Select(supplier => supplier.Name).FirstOrDefault(),
                purchase.PackageLitres, purchase.PackageCount, purchase.PackagePrice, purchase.RemainingLitres,
                purchase.OpeningBalance, purchase.CreatedAt, purchase.Unit,
                dbContext.CashEntries.Where(entry => entry.StockPurchaseId == purchase.Id).Select(entry => entry.CashAccount.Name).FirstOrDefault(),
                dbContext.CashEntries.Where(entry => entry.StockPurchaseId == purchase.Id).Select(entry => (decimal?)entry.Amount).FirstOrDefault()
                    ?? (!purchase.OpeningBalance && purchase.PackagePrice == 0 ? 0m : null),
                purchase.PackagePrice * (purchase.PackageCount / (purchase.BoxesPerCarton ?? 1)) +
                    (purchase.VatIncluded ? 0 : purchase.VatAmount),
                purchase.SaleUnitPrice, purchase.BoxesPerCarton)).ToListAsync(ct);

    public async Task<string?> ReceivePackagesAsync(Guid stockItemId, StockPurchaseInput input, CancellationToken ct)
    {
        await using var transaction = await BeginSupplierTransactionAsync(ct);
        var existing = await dbContext.StockPurchases.AsNoTracking()
            .SingleOrDefaultAsync(purchase => purchase.Id == input.RequestId, ct);
        var enteredAmount = input.EnteredAmount;
        var vatAmount = StockPurchase.CalculateVatAmount(enteredAmount, input.VatRate, input.VatIncluded);
        var paid = enteredAmount + (input.VatIncluded ? 0 : vatAmount);
        if (existing is not null)
        {
            var payment = await dbContext.CashEntries.AsNoTracking().SingleOrDefaultAsync(entry => entry.StockPurchaseId == existing.Id, ct);
            return existing.StockItemId == stockItemId && existing.SupplierId == input.SupplierId &&
                existing.PackageLitres == input.PackageLitres && existing.PackageCount == input.PackageCount &&
                existing.BoxesPerCarton == input.BoxesPerCarton &&
                existing.PackagePrice == input.PackagePrice && existing.SupplierInvoiceNumber == input.SupplierInvoiceNumber &&
                existing.SaleUnitPrice == input.SaleUnitPrice &&
                existing.VatRate == input.VatRate && existing.VatIncluded == input.VatIncluded && existing.VatAmount == vatAmount &&
                (!input.InvoiceDate.HasValue || existing.InvoiceDate == input.InvoiceDate) && (paid == 0 ||
                    payment?.CashAccountId == input.CashAccountId) ? null : BusinessExceptionMessages.PurchaseRequestConflict;
        }

        var item = await GetAsync(item => item.Id == stockItemId, enableTracking: true, cancellationToken: ct);
        if (item is null)
            return BusinessExceptionMessages.ItemNotFound;

        if (item.IsSellable && !input.SaleUnitPrice.HasValue)
            return BusinessExceptionMessages.SalePriceRequired;
        if (!item.IsSellable && input.SaleUnitPrice.HasValue)
            return BusinessExceptionMessages.SalePriceNotAllowed;

        var unit = StockUnits.Find(item.Unit);
        if (input.BoxesPerCarton.HasValue && (unit?.Unit is not (StockUnit.Litre or StockUnit.Piece) ||
            (unit.Unit == StockUnit.Piece && input.PackageLitres != 1m) || input.BoxesPerCarton.Value <= 0 ||
            input.PackageCount % input.BoxesPerCarton.Value != 0))
            return BusinessExceptionMessages.InvalidCarton;

        if (unit is null || input.PackageLitres % unit.Step != 0 ||
            (unit.Unit != StockUnit.Litre && input.BoxesPerCarton is null && input.PackageCount != 1))
            return BusinessExceptionMessages.InvalidUnitQuantity;

        if (paid > MaxAmount)
            return BusinessExceptionMessages.PaymentLimitExceeded;

        if (paid > 0 && !await dbContext.CashAccounts.AnyAsync(account => account.Id == input.CashAccountId, ct))
            return BusinessExceptionMessages.PaymentAccountRequired;

        var supplierRecord = await dbContext.Suppliers.AsNoTracking().SingleOrDefaultAsync(supplier => supplier.Id == input.SupplierId, ct);
        if (supplierRecord is null)
            return BusinessExceptionMessages.SupplierNotFound;

        var received = input.PackageLitres * input.PackageCount;
        if (received + item.Quantity > MaxLitres)
            return BusinessExceptionMessages.StockLimitExceeded;

        if (!item.TracksPackages && item.Quantity > 0)
        {
            if ((input.OpeningStockUnitPrice ?? item.PurchaseUnitPrice) is not decimal price ||
                (input.OpeningStockSupplierId ?? item.SupplierId) is not Guid supplier)
                return BusinessExceptionMessages.LegacyValuationRequired;

            if (supplier != input.SupplierId && !await dbContext.Suppliers.AnyAsync(entry => entry.Id == supplier, ct))
                return BusinessExceptionMessages.SupplierNotFound;

            var value = price * item.Quantity;
            if (value > MaxAmount)
                return BusinessExceptionMessages.LegacyValuationLimitExceeded;

            dbContext.StockPurchases.Add(NewPurchase(item.Id, supplier, item.Unit, item.Quantity, 1, value, true));
        }

        if (!item.TracksPackages)
        {
            var olderUses = await dbContext.SubServices.Where(service => service.StockItemId == item.Id &&
                service.StockPurchaseUnitPrice != null && service.StockQuantity > 0).ToListAsync(ct);
            foreach (var use in olderUses)
            {
                var oldQuantity = use.StockQuantity!.Value;
                var oldLot = NewPurchase(item.Id, use.SupplierId ?? item.SupplierId ?? input.SupplierId, item.Unit,
                    oldQuantity, 1, oldQuantity * use.StockPurchaseUnitPrice!.Value, true);
                oldLot.RemainingLitres = 0;
                dbContext.StockPurchases.Add(oldLot);
                var allocation = new StockConsumption
                {
                    Id = Guid.NewGuid(), SubServiceId = use.Id, StockPurchaseId = oldLot.Id,
                    Litres = oldQuantity, Sequence = 1
                };
                allocation.AssignTenant(RequireTenant());
                dbContext.StockConsumptions.Add(allocation);
                use.StockPurchaseUnitPrice = null;
            }
        }

        var receipt = NewPurchase(item.Id, input.SupplierId, item.Unit, input.PackageLitres, input.PackageCount, input.PackagePrice, false);
        receipt.Id = input.RequestId;
        receipt.BoxesPerCarton = input.BoxesPerCarton;
        receipt.InvoiceDate = input.InvoiceDate ?? ReportingPeriod.BusinessDate(DateTimeOffset.UtcNow);
        receipt.SupplierInvoiceNumber = input.SupplierInvoiceNumber;
        receipt.InvoiceSupplierName = supplierRecord.Name;
        receipt.InvoiceItemName = item.Name;
        receipt.SaleUnitPrice = input.SaleUnitPrice;
        receipt.VatRate = input.VatRate;
        receipt.VatIncluded = input.VatIncluded;
        receipt.VatAmount = vatAmount;
        dbContext.StockPurchases.Add(receipt);
        var now = DateTimeOffset.UtcNow;
        var purchaseReference = PurchaseReference(receipt.Id);
        var supplierBalance = await GetSupplierBalanceAsync(receipt.SupplierId, ct);
        var charge = AddSupplierMovement(receipt.SupplierId, SupplierMovementKind.Purchase, purchaseReference,
            0, paid, supplierBalance, ReportingPeriod.StartOfDay(receipt.InvoiceDate) ?? now, input.Description);
        if (paid > 0)
        {
            var settlement = AddSupplierMovement(receipt.SupplierId, SupplierMovementKind.Payment, purchaseReference,
                paid, 0, charge.Balance, now, input.Description);
            var payment = new CashEntry
            {
                Id = Guid.NewGuid(), RequestId = input.RequestId, StockPurchaseId = receipt.Id, CashAccountId = input.CashAccountId,
                AccountingTransactionId = settlement.Id,
                Kind = CashEntryKind.StockPurchase, Amount = paid,
                Description = WithReference(input.Description ?? "Mal alımı", purchaseReference),
                OccurredAt = now
            };
            payment.AssignTenant(RequireTenant());
            dbContext.CashEntries.Add(payment);
        }
        item.Quantity += received;
        item.TracksPackages = true;
        item.SupplierId = input.SupplierId;
        if (input.SaleUnitPrice.HasValue)
            item.SaleUnitPrice = input.SaleUnitPrice;
        try
        {
            await SaveSupplierTransactionAsync(transaction, ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return BusinessExceptionMessages.StockChanged;
        }
        catch (Exception exception) when (IsSerializationConflict(exception))
        {
            return BusinessExceptionMessages.StockChanged;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_StockPurchases" or "IX_CashEntries_TenantId_RequestId" })
        {
            return BusinessExceptionMessages.PurchaseRequestConflict;
        }
    }

    public async Task<StockPurchaseInvoiceDto?> GetPurchaseInvoiceAsync(Guid purchaseId, CancellationToken ct)
    {
        var purchase = await dbContext.StockPurchases.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == purchaseId && !item.OpeningBalance, ct);
        if (purchase is null)
            return null;

        var supplier = await dbContext.Suppliers.AsNoTracking().Where(item => item.Id == purchase.SupplierId)
            .Select(item => new StockPurchaseInvoicePartyDto(item.Name, item.Address,
                item.District == null ? null : item.District.Name, item.City == null ? null : item.City.Name,
                item.TaxOffice, item.TaxNumber, item.PhoneNumber, item.Email)).SingleOrDefaultAsync(ct);
        var buyer = await dbContext.Companies.AsNoTracking().Where(company => company.Id == purchase.TenantId)
            .Select(company => new StockPurchaseInvoicePartyDto(company.CompanyName, company.CompanyAddress,
                company.District == null ? null : company.District.Name, company.City == null ? null : company.City.Name,
                company.TaxOffice, company.TaxNumber, company.CompanyPhone, company.CompanyEmail)).SingleOrDefaultAsync(ct);
        var supplierName = purchase.InvoiceSupplierName ?? supplier?.Name ?? "";
        if (supplier is not null)
            supplier = supplier with { Name = supplierName };

        return new StockPurchaseInvoiceDto(purchase.Id, PurchaseReference(purchase.Id),
            purchase.InvoiceDate ?? ReportingPeriod.BusinessDate(purchase.CreatedAt), purchase.SupplierInvoiceNumber,
            supplierName, purchase.InvoiceItemName ?? "", purchase.Unit,
            purchase.PackageLitres, purchase.PackageCount, purchase.PackagePrice,
            purchase.PackageLitres * purchase.PackageCount, purchase.TotalAmount, purchase.NetAmount,
            purchase.VatAmount, purchase.VatRate, purchase.VatIncluded, supplier, buyer, purchase.BoxesPerCarton);
    }

    public async Task<string?> ReturnPurchaseAsync(Guid purchaseId, StockReturnInput input, CancellationToken ct)
    {
        await using var transaction = await BeginSupplierTransactionAsync(ct);
        var existing = await dbContext.StockReturns.AsNoTracking().SingleOrDefaultAsync(entry => entry.Id == input.RequestId, ct);
        if (existing is not null)
            return existing.StockPurchaseId == purchaseId && existing.Quantity == input.Quantity && existing.Note == input.Note &&
                (!input.RefundCashAccountId.HasValue ||
                    (await FindRefundAsync(existing.Id, ct)) is { } refund && refund.CashAccountId == input.RefundCashAccountId)
                ? null : BusinessExceptionMessages.StockReturnRequestConflict;

        var purchase = await dbContext.StockPurchases.Include(entry => entry.StockItem)
            .SingleOrDefaultAsync(entry => entry.Id == purchaseId && !entry.OpeningBalance, ct);
        if (purchase is null)
            return BusinessExceptionMessages.PurchaseNotFound;

        if (StockUnits.ToStockQuantity(purchase.Unit, null, input.Quantity) is not decimal quantity)
            return BusinessExceptionMessages.InvalidUnitQuantity;
        if (quantity > purchase.RemainingLitres || quantity > purchase.StockItem.Quantity)
            return BusinessExceptionMessages.InsufficientReturnStock;

        var previous = await dbContext.StockReturns.Where(entry => entry.StockPurchaseId == purchaseId)
            .GroupBy(_ => 1).Select(group => new
            {
                Quantity = group.Sum(entry => entry.Quantity),
                Net = group.Sum(entry => entry.NetAmount),
                Vat = group.Sum(entry => entry.VatAmount)
            }).SingleOrDefaultAsync(ct);
        var returnedShare = (quantity + (previous?.Quantity ?? 0)) / (purchase.PackageLitres * purchase.PackageCount);
        var stockReturn = new StockReturn
        {
            Id = input.RequestId, StockPurchaseId = purchaseId, Quantity = quantity, Note = input.Note,
            InvoiceDate = ReportingPeriod.BusinessDate(DateTimeOffset.UtcNow),
            NetAmount = decimal.Round(purchase.NetAmount * returnedShare, 2, MidpointRounding.AwayFromZero) - (previous?.Net ?? 0),
            VatAmount = decimal.Round(purchase.VatAmount * returnedShare, 2, MidpointRounding.AwayFromZero) - (previous?.Vat ?? 0)
        };
        stockReturn.AssignTenant(RequireTenant());
        var returnedTotal = stockReturn.NetAmount + stockReturn.VatAmount;
        if (input.RefundCashAccountId is Guid refundAccountId)
        {
            if (returnedTotal <= 0)
                return BusinessExceptionMessages.NoReturnRefundDue;
            if (!await dbContext.CashAccounts.AnyAsync(account => account.Id == refundAccountId, ct))
                return BusinessExceptionMessages.ReturnRefundAccountRequired;
        }

        var now = DateTimeOffset.UtcNow;
        var reference = ReturnReference(stockReturn.Id);
        var balance = await GetSupplierBalanceAsync(purchase.SupplierId, ct);
        var credit = AddSupplierMovement(purchase.SupplierId, SupplierMovementKind.Return, reference,
            returnedTotal, 0, balance, now, stockReturn.Note);
        if (input.RefundCashAccountId is Guid cashAccountId)
            AddRefund(stockReturn, purchase.SupplierId, cashAccountId, input.RequestId, credit.Balance, now);

        purchase.RemainingLitres -= quantity;
        purchase.StockItem.Quantity -= quantity;
        dbContext.StockReturns.Add(stockReturn);

        try
        {
            await SaveSupplierTransactionAsync(transaction, ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return BusinessExceptionMessages.StockChanged;
        }
        catch (Exception exception) when (IsSerializationConflict(exception))
        {
            return BusinessExceptionMessages.StockChanged;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return BusinessExceptionMessages.StockReturnRequestConflict;
        }
    }

    public Task<List<StockReturnDto>> ListReturnsAsync(Guid purchaseId, CancellationToken ct) =>
        dbContext.StockReturns.AsNoTracking().Where(entry => entry.StockPurchaseId == purchaseId)
            .OrderByDescending(entry => entry.CreatedAt).ThenByDescending(entry => entry.Id)
            .Select(entry => new StockReturnDto(entry.Id, entry.Quantity, entry.InvoiceDate, entry.NetAmount, entry.VatAmount, entry.Note,
                dbContext.CashEntries.Any(cash => cash.Kind == CashEntryKind.StockReturnRefund && cash.StockReturnId == entry.Id)))
            .ToListAsync(ct);

    public async Task<StockReturnInvoiceDto?> GetReturnInvoiceAsync(Guid purchaseId, Guid returnId, CancellationToken ct)
    {
        var entry = await dbContext.StockReturns.AsNoTracking()
            .Where(entry => entry.Id == returnId && entry.StockPurchaseId == purchaseId)
            .Select(entry => new StockReturnDto(entry.Id, entry.Quantity, entry.InvoiceDate, entry.NetAmount, entry.VatAmount, entry.Note,
                dbContext.CashEntries.Any(cash => cash.Kind == CashEntryKind.StockReturnRefund && cash.StockReturnId == entry.Id)))
            .SingleOrDefaultAsync(ct);
        if (entry is null)
            return null;

        var purchase = await GetPurchaseInvoiceAsync(purchaseId, ct);
        return purchase is null ? null : new StockReturnInvoiceDto(ReturnReference(returnId), entry, purchase);
    }

    public async Task<string?> PostHistoricalPurchasePaymentAsync(Guid purchaseId, HistoricalPurchasePaymentInput input, CancellationToken ct)
    {
        await using var transaction = await BeginSupplierTransactionAsync(ct);
        var purchase = await dbContext.StockPurchases.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == purchaseId && !item.OpeningBalance, ct);
        if (purchase is null)
            return BusinessExceptionMessages.PurchaseNotFound;

        var amount = purchase.TotalAmount;
        if (amount <= 0 || amount > MaxAmount || decimal.Round(amount, 2) != amount)
            return BusinessExceptionMessages.NoPurchasePaymentDue;

        var date = ReportingPeriod.StartOfDay(input.PaymentDate)!.Value;
        var legacyDescription = string.IsNullOrEmpty(input.Description) ? "Geçmiş mal alımı ödemesi" : input.Description;
        var description = WithReference(legacyDescription, PurchaseReference(purchaseId));
        var existing = await FindPurchasePaymentAsync(purchaseId, input.RequestId, ct);
        if (existing is not null)
            return MatchPurchasePayment(existing, purchaseId, input, date, description, legacyDescription);

        if (!await dbContext.CashAccounts.AnyAsync(account => account.Id == input.CashAccountId, ct))
            return BusinessExceptionMessages.PaymentAccountRequired;

        var reference = PurchaseReference(purchaseId);
        var balance = await GetSupplierBalanceAsync(purchase.SupplierId, ct);
        var settlement = AddSupplierMovement(purchase.SupplierId, SupplierMovementKind.Payment, reference,
            amount, 0, balance, date, input.Description);
        var payment = new CashEntry
        {
            Id = Guid.NewGuid(), RequestId = input.RequestId, StockPurchaseId = purchaseId, CashAccountId = input.CashAccountId,
            AccountingTransactionId = settlement.Id,
            Kind = CashEntryKind.StockPurchase, Amount = amount, Description = description, OccurredAt = date
        };
        payment.AssignTenant(RequireTenant());
        dbContext.CashEntries.Add(payment);
        try
        {
            await SaveSupplierTransactionAsync(transaction, ct);
            return null;
        }
        catch (Exception exception) when (IsSerializationConflict(exception))
        {
            return BusinessExceptionMessages.StockChanged;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return BusinessExceptionMessages.PurchaseRequestConflict;
        }
    }

    public async Task<string?> RefundPurchaseReturnAsync(Guid purchaseId, Guid returnId, StockReturnRefundInput input, CancellationToken ct)
    {
        await using var transaction = await BeginSupplierTransactionAsync(ct);
        var stockReturn = await dbContext.StockReturns.AsNoTracking().Include(entry => entry.StockPurchase)
            .SingleOrDefaultAsync(entry => entry.Id == returnId && entry.StockPurchaseId == purchaseId, ct);
        if (stockReturn is null)
            return BusinessExceptionMessages.StockReturnNotFound;

        var existing = await FindRefundAsync(returnId, ct);
        if (existing is not null)
            return existing.CashAccountId == input.CashAccountId && existing.RequestId == input.RequestId
                ? null : BusinessExceptionMessages.ReturnRefundAlreadyRecorded;

        if (stockReturn.NetAmount + stockReturn.VatAmount <= 0)
            return BusinessExceptionMessages.NoReturnRefundDue;
        if (!await dbContext.CashAccounts.AnyAsync(account => account.Id == input.CashAccountId, ct))
            return BusinessExceptionMessages.ReturnRefundAccountRequired;

        var supplierId = stockReturn.StockPurchase.SupplierId;
        var balance = await GetSupplierBalanceAsync(supplierId, ct);
        AddRefund(stockReturn, supplierId, input.CashAccountId, input.RequestId, balance, DateTimeOffset.UtcNow);
        try
        {
            await SaveSupplierTransactionAsync(transaction, ct);
            return null;
        }
        catch (Exception exception) when (IsSerializationConflict(exception))
        {
            return BusinessExceptionMessages.StockChanged;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return BusinessExceptionMessages.ReturnRefundAlreadyRecorded;
        }
    }

    private void AddRefund(StockReturn stockReturn, Guid supplierId, Guid accountId, Guid requestId, decimal balance, DateTimeOffset date)
    {
        var reference = ReturnReference(stockReturn.Id);
        var amount = stockReturn.NetAmount + stockReturn.VatAmount;
        var settlement = AddSupplierMovement(supplierId, SupplierMovementKind.Refund, reference, 0, amount, balance, date, stockReturn.Note);
        var refund = new CashEntry
        {
            Id = Guid.NewGuid(), RequestId = requestId, CashAccountId = accountId, StockReturnId = stockReturn.Id,
            AccountingTransactionId = settlement.Id, Kind = CashEntryKind.StockReturnRefund,
            Amount = amount, Description = WithReference(stockReturn.Note ?? "Tedarikçi iade tahsilatı", reference), OccurredAt = date
        };
        refund.AssignTenant(RequireTenant());
        dbContext.CashEntries.Add(refund);
    }

    private static string PurchaseReference(Guid id) => $"MAL-{id:N}";
    private static string ReturnReference(Guid id) => $"IADE-{id:N}";
    private static string WithReference(string description, string reference) => $"{description} · {reference}";

    private Task<CashEntry?> FindRefundAsync(Guid id, CancellationToken ct) => dbContext.CashEntries.AsNoTracking()
        .SingleOrDefaultAsync(entry => entry.StockReturnId == id && entry.Kind == CashEntryKind.StockReturnRefund, ct);

    private Task<decimal> GetSupplierBalanceAsync(Guid id, CancellationToken ct) => dbContext.AccountingTransactions
        .Where(entry => entry.AccountOwnerType == (int)AccountOwnerTypeEnum.Supplier && entry.AccountOwnerId == id)
        .SumAsync(entry => entry.Debt - entry.Claim, ct);

    private AccountingTransaction AddSupplierMovement(Guid supplierId, SupplierMovementKind kind, string reference, decimal debt,
        decimal claim, decimal balance, DateTimeOffset date, string? note)
    {
        var entry = new AccountingTransaction
        {
            Id = Guid.NewGuid(), AccountOwnerId = supplierId, AccountOwnerType = (int)AccountOwnerTypeEnum.Supplier,
            TransactionType = (int)kind, ReferenceNumber = reference, Description = note, TransactionDate = date.UtcDateTime,
            Debt = debt, Claim = claim, Balance = balance + debt - claim
        };
        entry.AssignTenant(RequireTenant());
        dbContext.AccountingTransactions.Add(entry);
        return entry;
    }

    private async Task<IDbContextTransaction?> BeginSupplierTransactionAsync(CancellationToken ct) =>
        dbContext.Database.IsRelational() ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;

    private async Task SaveSupplierTransactionAsync(IDbContextTransaction? transaction, CancellationToken ct)
    {
        await dbContext.SaveChangesAsync(ct);
        if (transaction is not null)
            await transaction.CommitAsync(ct);
    }

    private static bool IsSerializationConflict(Exception exception) =>
        (exception as PostgresException ?? exception.InnerException as PostgresException) is
            { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected };

    private Task<CashEntry?> FindPurchasePaymentAsync(Guid purchaseId, Guid requestId, CancellationToken ct) =>
        dbContext.CashEntries.AsNoTracking().Where(entry => entry.RequestId == requestId || entry.StockPurchaseId == purchaseId)
            .OrderByDescending(entry => entry.RequestId == requestId).FirstOrDefaultAsync(ct);

    private static string? MatchPurchasePayment(CashEntry entry, Guid purchaseId, HistoricalPurchasePaymentInput input,
        DateTimeOffset date, string description, string legacyDescription)
    {
        if (entry.RequestId != input.RequestId)
            return BusinessExceptionMessages.PurchaseAlreadyPaid;

        return entry.StockPurchaseId == purchaseId && entry.CashAccountId == input.CashAccountId &&
            entry.OccurredAt == date && (entry.Description == description || entry.Description == legacyDescription)
            ? null : BusinessExceptionMessages.PurchaseRequestConflict;
    }

    public async Task<StockActivityReport> GetActivityAsync(DateTimeOffset? from, DateTimeOffset? until, int page, CancellationToken ct)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var purchases = dbContext.StockPurchases.AsNoTracking().Where(purchase => !purchase.OpeningBalance);
        var usage = dbContext.SubServices.AsNoTracking().Where(service => service.StockItemId != null &&
            service.StockQuantity != null && service.StockUnit != null);
        if (from.HasValue)
        {
            purchases = purchases.Where(purchase => purchase.CreatedAt >= from);
            usage = usage.Where(service => service.OperationDate >= from.Value.UtcDateTime);
        }
        if (until.HasValue)
        {
            purchases = purchases.Where(purchase => purchase.CreatedAt < until);
            usage = usage.Where(service => service.OperationDate < until.Value.UtcDateTime);
        }

        var offset = (page - 1) * PageSize;
        var purchased = await purchases.OrderByDescending(purchase => purchase.CreatedAt).ThenByDescending(purchase => purchase.Id)
            .Skip(offset).Take(PageSize + 1)
            .Select(purchase => new StockActivityPurchase(purchase.Id, purchase.StockItem.Name, purchase.Unit,
                purchase.CreatedAt, purchase.PackageLitres * purchase.PackageCount,
                purchase.PackagePrice * (purchase.PackageCount / (purchase.BoxesPerCarton ?? 1)) +
                    (purchase.VatIncluded ? 0 : purchase.VatAmount),
                dbContext.CashEntries.Where(entry => entry.StockPurchaseId == purchase.Id).Select(entry => (decimal?)entry.Amount).FirstOrDefault()
                    ?? (purchase.PackagePrice == 0 ? 0m : null),
                dbContext.Suppliers.Where(supplier => supplier.Id == purchase.SupplierId).Select(supplier => supplier.Name).FirstOrDefault(),
                dbContext.CashEntries.Where(entry => entry.StockPurchaseId == purchase.Id).Select(entry => entry.CashAccount.Name).FirstOrDefault()))
            .ToListAsync(ct);
        var used = await usage.OrderByDescending(service => service.OperationDate).ThenByDescending(service => service.Id)
            .Skip(offset).Take(PageSize + 1)
            .Select(service => new StockUsageRow(service.Id, service.MainServiceId, service.Operation,
                service.Material ?? "", service.MainService.Vehicle == null ? null : service.MainService.Vehicle.Plate,
                service.OperationDate, service.StockQuantity!.Value, service.StockUnit!, service.MaterialCost ?? 0,
                service.StockPurchaseCost, service.MainService.ServiceStatus))
            .ToListAsync(ct);

        var morePurchases = purchased.Count > PageSize;
        var moreUsage = used.Count > PageSize;
        if (morePurchases) purchased.RemoveAt(PageSize);
        if (moreUsage) used.RemoveAt(PageSize);
        var totals = await usage.Where(service => service.MainService.ServiceStatus == (int)MainServiceStatusEnum.Done)
            .GroupBy(_ => 1).Select(group => new
            {
                Margin = group.Where(service => service.StockPurchaseCost.HasValue)
                    .Sum(service => (service.MaterialCost ?? 0) - service.StockPurchaseCost!.Value),
                Uncosted = group.Count(service => !service.StockPurchaseCost.HasValue)
            }).SingleOrDefaultAsync(ct);
        await transaction.CommitAsync(ct);
        return new(purchased, used, morePurchases, moreUsage, totals?.Margin ?? 0m, totals?.Uncosted ?? 0);
    }

    public async Task<StockQuantityResult> AdjustQuantityAsync(Guid itemId, string unit, decimal usageDelta, CancellationToken ct)
    {
        var item = await GetAsync(item => item.Id == itemId, enableTracking: true, cancellationToken: ct);
        if (item is null || item.Unit != unit || item.TracksPackages)
            return new(null, BusinessExceptionMessages.ItemOrUnitNotFound);

        if (item.Quantity - usageDelta < 0)
            return new(null, BusinessExceptionMessages.InsufficientStock);

        if (item.Quantity - usageDelta > MaxLitres)
            return new(null, BusinessExceptionMessages.ReturnLimitExceeded);

        item.Quantity -= usageDelta;
        return new(item.PurchaseUnitPrice);
    }

    public async Task<StockUsageResult> AdjustUsageAsync(Guid subServiceId, Guid? itemId, decimal litres,
        bool preserveUntracked, CancellationToken ct)
    {
        if (preserveUntracked)
            return new(null);

        var allocations = await dbContext.StockConsumptions.Include(allocation => allocation.StockPurchase)
            .Where(allocation => allocation.SubServiceId == subServiceId)
            .OrderBy(allocation => allocation.Sequence).ToListAsync(ct);
        var target = itemId is Guid selectedId
            ? await GetAsync(item => item.Id == selectedId && item.TracksPackages, enableTracking: true, cancellationToken: ct)
            : null;
        var sameItem = target is not null && allocations.Count > 0 &&
            allocations[0].StockPurchase.StockItemId == target.Id;
        var allocated = allocations.Sum(allocation => allocation.Litres);
        var needed = target is not null ? litres - (sameItem ? allocated : 0) : 0;
        if (target is not null && needed > target.Quantity)
            return new(null, BusinessExceptionMessages.InsufficientStock);

        var restore = !sameItem ? allocated : Math.Max(0, -needed);
        if (restore > 0)
        {
            var oldItemId = allocations[0].StockPurchase.StockItemId;
            var oldItem = sameItem ? target! : await Query().SingleAsync(item => item.Id == oldItemId, ct);
            if (oldItem.Quantity + restore > MaxLitres)
                return new(null, BusinessExceptionMessages.ReturnLimitExceeded);

            oldItem.Quantity += restore;
            for (var index = allocations.Count - 1; index >= 0 && restore > 0; index--)
            {
                var allocation = allocations[index];
                var restored = Math.Min(restore, allocation.Litres);
                allocation.StockPurchase.RemainingLitres += restored;
                allocation.Litres -= restored;
                restore -= restored;
                if (allocation.Litres == 0)
                {
                    dbContext.StockConsumptions.Remove(allocation);
                    allocations.RemoveAt(index);
                }
            }
        }

        if (target is null)
            return new(null);

        if (needed > 0)
        {
            var purchases = await dbContext.StockPurchases.Where(purchase =>
                    purchase.StockItemId == target.Id && purchase.RemainingLitres > 0)
                .OrderBy(purchase => purchase.CreatedAt).ThenBy(purchase => purchase.Id).ToListAsync(ct);
            var remaining = needed;
            if (StockUnits.Find(target.Unit)?.Unit == StockUnit.Litre)
                foreach (var purchase in purchases)
                    Allocate(purchase, purchase.OpeningBalance ? purchase.RemainingLitres : purchase.RemainingLitres % purchase.PackageLitres);
            foreach (var purchase in purchases)
                Allocate(purchase, purchase.RemainingLitres);

            if (remaining > 0)
                return new(null, BusinessExceptionMessages.InsufficientBatchBalance);

            target.Quantity -= needed;

            void Allocate(StockPurchase purchase, decimal available)
            {
                var amount = Math.Min(remaining, available);
                if (amount <= 0)
                    return;

                var allocation = new StockConsumption
                {
                    Id = Guid.NewGuid(), SubServiceId = subServiceId, StockPurchaseId = purchase.Id,
                    Sequence = allocations.Count == 0 ? 1 : allocations[^1].Sequence + 1, Litres = amount
                };
                allocation.AssignTenant(RequireTenant());
                allocation.StockPurchase = purchase;
                dbContext.StockConsumptions.Add(allocation);
                allocations.Add(allocation);
                purchase.RemainingLitres -= amount;
                remaining -= amount;
            }
        }

        var cost = decimal.Round(allocations.Sum(allocation => allocation.Litres *
            (allocation.StockPurchase.NetAmount / allocation.StockPurchase.PackageCount) /
            allocation.StockPurchase.PackageLitres), 2, MidpointRounding.AwayFromZero);
        return cost > MaxAmount
            ? new(null, BusinessExceptionMessages.UsagePurchaseLimitExceeded)
            : new(cost);
    }

    private StockPurchase NewPurchase(Guid itemId, Guid supplierId, string unit, decimal litres, int count,
        decimal price, bool openingBalance)
    {
        var purchase = new StockPurchase
        {
            Id = Guid.NewGuid(), StockItemId = itemId, SupplierId = supplierId, PackageLitres = litres,
            Unit = unit, PackageCount = count, PackagePrice = price, RemainingLitres = litres * count, OpeningBalance = openingBalance
        };
        purchase.AssignTenant(RequireTenant());
        return purchase;
    }

    public async Task<StockSaveResult> SaveItemAsync(Guid? id, StockItemInput input, CancellationToken ct)
    {
        var item = id.HasValue
            ? await GetAsync(item => item.Id == id, enableTracking: true, cancellationToken: ct)
            : new StockItem { Id = Guid.NewGuid() };
        if (item is null)
            return StockSaveResult.MissingItem;

        if (id.HasValue && input.Version != item.Version)
            return StockSaveResult.Conflict;

        if ((id.HasValue && input.Quantity.HasValue && input.Quantity != item.Quantity) ||
            (!id.HasValue && input.Quantity.GetValueOrDefault() != 0) ||
            ((item.TracksPackages || item.Quantity > 0) && input.Unit != item.Unit))
            return StockSaveResult.PackageStock;

        if (id.HasValue && input.Unit != item.Unit && await dbContext.SubServices.AnyAsync(
            service => service.StockItemId == item.Id && service.StockPurchaseUnitPrice != null, ct))
            return StockSaveResult.UnitInUse;

        if (!await dbContext.StockCategories.AnyAsync(category => category.Id == input.CategoryId, ct))
            return StockSaveResult.MissingCategory;

        item.CategoryId = input.CategoryId;
        item.Name = input.Name!;
        item.Code = input.Code;
        item.Brand = input.Brand;
        if (item.Unit != input.Unit)
        {
            item.Unit = input.Unit!;
            item.SaleUnitPrice = null;
            item.PurchaseUnitPrice = null;
        }
        item.IsSellable = input.IsSellable;
        if (!id.HasValue)
        {
            await AddAsync(item, ct);
        }

        try
        {
            await dbContext.SaveChangesAsync(ct);
            return StockSaveResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return StockSaveResult.Conflict;
        }
    }
}
