using Adoroid.CarService.Application.Features.Stock;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class StockRepository(CarServiceDbContext dbContext, ICurrentTenantProvider<Guid> tenantProvider) : IStockRepository
{
    private const int PageSize = 25;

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
                item.IsSellable, item.SaleUnitPrice)).ToListAsync(ct);
        var hasMore = results.Count > PageSize;
        if (hasMore)
            results.RemoveAt(PageSize);

        return new StockPage(results, hasMore);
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
