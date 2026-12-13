using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.Stock.Abstracts;

public interface IStockRepository : ITenantRepository<StockItem, Guid, Guid>,
    IAsyncTenantRepository<StockItem, Guid, Guid>
{
    Task<List<StockCategoryDto>> ListCategoriesAsync(CancellationToken ct);
    Task<StockCategorySaveResult> SaveCategoryAsync(Guid? id, string name, CancellationToken ct);
    Task<StockPage> ListItemsAsync(Guid? categoryId, string? search, int page, CancellationToken ct, bool sellableOnly = false);
    Task<StockItem?> GetSellableItemAsync(Guid id, CancellationToken ct);
    Task<bool> IsBatchTrackedAsync(Guid id, CancellationToken ct);
    Task<List<StockSupplierDto>> ListSuppliersAsync(CancellationToken ct);
    Task<StockSaveResult> SaveItemAsync(Guid? id, StockItemInput input, CancellationToken ct);
    Task<List<StockPurchaseDto>> ListPurchasesAsync(Guid stockItemId, CancellationToken ct);
    Task<StockPurchaseInvoiceDto?> GetPurchaseInvoiceAsync(Guid purchaseId, CancellationToken ct);
    Task<string?> ReturnPurchaseAsync(Guid purchaseId, StockReturnInput input, CancellationToken ct);
    Task<string?> RefundPurchaseReturnAsync(Guid purchaseId, Guid returnId, StockReturnRefundInput input, CancellationToken ct);
    Task<List<StockReturnDto>> ListReturnsAsync(Guid purchaseId, CancellationToken ct);
    Task<StockReturnInvoiceDto?> GetReturnInvoiceAsync(Guid purchaseId, Guid returnId, CancellationToken ct);
    Task<string?> PostHistoricalPurchasePaymentAsync(Guid purchaseId, HistoricalPurchasePaymentInput input, CancellationToken ct);
    Task<string?> ReceivePackagesAsync(Guid stockItemId, StockPurchaseInput input, CancellationToken ct);
    Task<StockActivityReport> GetActivityAsync(DateTimeOffset? from, DateTimeOffset? until, int page, CancellationToken ct);
    Task<StockUsageResult> AdjustUsageAsync(Guid subServiceId, Guid? itemId, decimal litres, bool preserveUntracked, CancellationToken ct);
    Task<StockQuantityResult> AdjustQuantityAsync(Guid itemId, string unit, decimal usageDelta, CancellationToken ct);
}



