namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockPage(List<StockItemDto> Items, bool HasMore);
