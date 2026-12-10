namespace Adoroid.CarService.Application.Features.Stock;

public interface IStockRepository
{
    Task<List<StockCategoryDto>> ListCategoriesAsync(CancellationToken ct);
    Task<StockCategorySaveResult> SaveCategoryAsync(Guid? id, string name, CancellationToken ct);
    Task<StockPage> ListItemsAsync(Guid? categoryId, string? search, int page, CancellationToken ct);
    Task<StockSaveResult> SaveItemAsync(Guid? id, StockItemInput input, CancellationToken ct);
}

public sealed record StockCategoryDto(Guid Id, string Name);
public sealed record StockCategoryInput(string? Name);
public sealed record StockItemInput(Guid CategoryId, string? Name, string? Code, string? Brand, string? Unit,
    decimal? Quantity, uint? Version);
public sealed record StockItemDto(Guid Id, Guid CategoryId, string Name, string? Code, string? Brand, string Unit,
    decimal Quantity, uint Version);
public sealed record StockPage(List<StockItemDto> Items, bool HasMore);
public enum StockCategorySaveResult { Saved, Missing, Duplicate }
public enum StockSaveResult { Saved, MissingItem, MissingCategory, Conflict }
