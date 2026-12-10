namespace Adoroid.CarService.Application.Features.Stock;

using Adoroid.CarService.Domain.Entities;

public interface IStockRepository
{
    Task<List<StockCategoryDto>> ListCategoriesAsync(CancellationToken ct);
    Task<StockCategorySaveResult> SaveCategoryAsync(Guid? id, string name, CancellationToken ct);
    Task<StockPage> ListItemsAsync(Guid? categoryId, string? search, int page, CancellationToken ct, bool sellableOnly = false);
    Task<StockItem?> GetSellableItemAsync(Guid id, CancellationToken ct);
    Task<List<StockSupplierDto>> ListSuppliersAsync(CancellationToken ct);
    Task<StockSaveResult> SaveItemAsync(Guid? id, StockItemInput input, CancellationToken ct);
    Task<List<StockPurchaseDto>> ListPurchasesAsync(Guid stockItemId, CancellationToken ct);
    Task<string?> ReceivePackagesAsync(Guid stockItemId, StockPurchaseInput input, CancellationToken ct);
    Task<StockUsageResult> AdjustUsageAsync(Guid subServiceId, Guid? itemId, decimal litres, bool preserveUntracked, CancellationToken ct);
    Task<StockQuantityResult> AdjustQuantityAsync(Guid itemId, string unit, decimal usageDelta, CancellationToken ct);
}

public sealed record StockCategoryDto(Guid Id, string Name);
public sealed record StockCategoryInput(string? Name);
public sealed record StockSupplierDto(Guid Id, string Name);
public sealed record StockItemInput(Guid CategoryId, string? Name, string? Code, string? Brand, string? Unit,
    decimal? Quantity, uint? Version, Guid? SupplierId = null, decimal? PurchaseUnitPrice = null,
    bool IsSellable = false, decimal? SaleUnitPrice = null);
public sealed record StockItemDto(Guid Id, Guid CategoryId, string Name, string? Code, string? Brand, string Unit,
    decimal Quantity, uint Version, Guid? SupplierId, string? SupplierName, decimal? PurchaseUnitPrice,
    bool IsSellable, decimal? SaleUnitPrice, bool TracksPackages);
public sealed record StockPurchaseInput(Guid RequestId, Guid SupplierId, decimal PackageLitres, int PackageCount, decimal PackagePrice);
public sealed record StockPurchaseDto(Guid Id, string? SupplierName, decimal PackageLitres, int PackageCount,
    decimal PackagePrice, decimal RemainingLitres, bool OpeningBalance, DateTimeOffset ReceivedAt);
public sealed record StockUsageResult(decimal? PurchaseCost, string? Error = null);
public sealed record StockQuantityResult(decimal? PurchaseUnitPrice, string? Error = null);
public sealed record StockPage(List<StockItemDto> Items, bool HasMore);
public enum StockCategorySaveResult { Saved, Missing, Duplicate }
public enum StockSaveResult { Saved, MissingItem, MissingCategory, MissingSupplier, PackageStock, UnitInUse, Conflict }
