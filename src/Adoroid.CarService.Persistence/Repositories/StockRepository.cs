using Adoroid.CarService.Application.Features.Stock;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class StockRepository(CarServiceDbContext dbContext, ICurrentTenantProvider<Guid> tenantProvider) : IStockRepository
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
            category.AssignTenant(tenantProvider.TenantId);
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
        dbContext.StockItems.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == id && item.IsSellable && item.SaleUnitPrice != null, ct);

    public async Task<StockPage> ListItemsAsync(Guid? categoryId, string? search, int page, CancellationToken ct, bool sellableOnly = false)
    {
        var query = dbContext.StockItems.AsNoTracking();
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
                purchase.OpeningBalance, purchase.CreatedAt)).ToListAsync(ct);

    public async Task<string?> ReceivePackagesAsync(Guid stockItemId, StockPurchaseInput input, CancellationToken ct)
    {
        var existing = await dbContext.StockPurchases.AsNoTracking()
            .SingleOrDefaultAsync(purchase => purchase.Id == input.RequestId, ct);
        if (existing is not null)
            return existing.StockItemId == stockItemId && existing.SupplierId == input.SupplierId &&
                existing.PackageLitres == input.PackageLitres && existing.PackageCount == input.PackageCount &&
                existing.PackagePrice == input.PackagePrice ? null : "Bu stok giriş numarası daha önce kullanıldı.";

        var item = await dbContext.StockItems.SingleOrDefaultAsync(item => item.Id == stockItemId, ct);
        if (item is null || item.Unit != "litre")
            return "Litre birimiyle kayıtlı stok malzemesi bulunamadı.";

        if (!await dbContext.Suppliers.AnyAsync(supplier => supplier.Id == input.SupplierId, ct))
            return "Tedarikçi bulunamadı.";

        var received = input.PackageLitres * input.PackageCount;
        if (received + item.Quantity > MaxLitres)
            return "Toplam stok miktarı kayıt sınırını aşıyor.";

        if (!item.TracksPackages && item.Quantity > 0)
        {
            if (item.PurchaseUnitPrice is not decimal price || item.SupplierId is not Guid supplier)
                return "Mevcut litre bakiyesini taşımak için stok kartına tedarikçi ve birim alış fiyatı girin.";

            var value = price * item.Quantity;
            if (value > MaxAmount)
                return "Mevcut stok bakiyesinin alış tutarı kayıt sınırını aşıyor.";

            dbContext.StockPurchases.Add(NewPurchase(item.Id, supplier, item.Quantity, 1, value, true));
        }

        var receipt = NewPurchase(item.Id, input.SupplierId, input.PackageLitres, input.PackageCount, input.PackagePrice, false);
        receipt.Id = input.RequestId;
        dbContext.StockPurchases.Add(receipt);
        item.Quantity += received;
        item.TracksPackages = true;
        try
        {
            await dbContext.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return "Stok başka bir işlemde değişti. Listeyi yenileyip tekrar deneyin.";
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_StockPurchases" })
        {
            return "Bu stok giriş numarası daha önce kullanıldı.";
        }
    }

    public async Task<StockQuantityResult> AdjustQuantityAsync(Guid itemId, string unit, decimal usageDelta, CancellationToken ct)
    {
        var item = await dbContext.StockItems.SingleOrDefaultAsync(item => item.Id == itemId, ct);
        if (item is null || item.Unit != unit || item.TracksPackages)
            return new(null, "Stok malzemesi veya kayıtlı birimi bulunamadı.");

        if (item.Quantity - usageDelta < 0)
            return new(null, "Bu işlem için stokta yeterli malzeme yok.");

        if (item.Quantity - usageDelta > MaxLitres)
            return new(null, "İade sonrası stok miktarı kayıt sınırını aşıyor.");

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
            ? await dbContext.StockItems.SingleOrDefaultAsync(item => item.Id == selectedId && item.TracksPackages, ct)
            : null;
        var sameItem = target is not null && allocations.Count > 0 &&
            allocations[0].StockPurchase.StockItemId == target.Id;
        var allocated = allocations.Sum(allocation => allocation.Litres);
        var needed = target is not null ? litres - (sameItem ? allocated : 0) : 0;
        if (target is not null && needed > target.Quantity)
            return new(null, "Bu işlem için yeterli litre stoku yok.");

        var restore = !sameItem ? allocated : Math.Max(0, -needed);
        if (restore > 0)
        {
            var oldItemId = allocations[0].StockPurchase.StockItemId;
            var oldItem = sameItem ? target! : await dbContext.StockItems.SingleAsync(item => item.Id == oldItemId, ct);
            if (oldItem.Quantity + restore > MaxLitres)
                return new(null, "İade sonrası stok miktarı kayıt sınırını aşıyor.");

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
            foreach (var purchase in purchases)
                Allocate(purchase, purchase.OpeningBalance ? purchase.RemainingLitres : purchase.RemainingLitres % purchase.PackageLitres);
            foreach (var purchase in purchases)
                Allocate(purchase, purchase.RemainingLitres);

            if (remaining > 0)
                return new(null, "Paket bakiyesi yetersiz. Stok girişlerini kontrol edin.");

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
                allocation.AssignTenant(tenantProvider.TenantId);
                allocation.StockPurchase = purchase;
                dbContext.StockConsumptions.Add(allocation);
                allocations.Add(allocation);
                purchase.RemainingLitres -= amount;
                remaining -= amount;
            }
        }

        var cost = decimal.Round(allocations.Sum(allocation => allocation.Litres *
            allocation.StockPurchase.PackagePrice / allocation.StockPurchase.PackageLitres), 2, MidpointRounding.AwayFromZero);
        return cost > MaxAmount
            ? new(null, "Kullanılan malzemenin alış maliyeti kayıt sınırını aşıyor.")
            : new(cost);
    }

    private StockPurchase NewPurchase(Guid itemId, Guid supplierId, decimal litres, int count,
        decimal price, bool openingBalance)
    {
        var purchase = new StockPurchase
        {
            Id = Guid.NewGuid(), StockItemId = itemId, SupplierId = supplierId, PackageLitres = litres,
            PackageCount = count, PackagePrice = price, RemainingLitres = litres * count, OpeningBalance = openingBalance
        };
        purchase.AssignTenant(tenantProvider.TenantId);
        return purchase;
    }

    public async Task<StockSaveResult> SaveItemAsync(Guid? id, StockItemInput input, CancellationToken ct)
    {
        var item = id.HasValue
            ? await dbContext.StockItems.SingleOrDefaultAsync(item => item.Id == id, ct)
            : new StockItem { Id = Guid.NewGuid() };
        if (item is null)
            return StockSaveResult.MissingItem;

        if (id.HasValue && input.Version != item.Version)
            return StockSaveResult.Conflict;

        if (item.TracksPackages && (input.Unit != item.Unit || input.Quantity != item.Quantity))
            return StockSaveResult.PackageStock;

        if (id.HasValue && input.Unit != item.Unit && await dbContext.SubServices.AnyAsync(
            service => service.StockItemId == item.Id && service.StockPurchaseUnitPrice != null, ct))
            return StockSaveResult.UnitInUse;

        if (!await dbContext.StockCategories.AnyAsync(category => category.Id == input.CategoryId, ct))
            return StockSaveResult.MissingCategory;

        if (!await dbContext.Suppliers.AnyAsync(supplier => supplier.Id == input.SupplierId, ct))
            return StockSaveResult.MissingSupplier;

        item.CategoryId = input.CategoryId;
        item.Name = input.Name!;
        item.Code = input.Code;
        item.Brand = input.Brand;
        item.Unit = input.Unit!;
        item.Quantity = input.Quantity!.Value;
        item.SupplierId = input.SupplierId;
        item.PurchaseUnitPrice = input.PurchaseUnitPrice;
        item.IsSellable = input.IsSellable;
        item.SaleUnitPrice = input.IsSellable ? input.SaleUnitPrice : null;
        if (!id.HasValue)
        {
            item.AssignTenant(tenantProvider.TenantId);
            dbContext.StockItems.Add(item);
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
