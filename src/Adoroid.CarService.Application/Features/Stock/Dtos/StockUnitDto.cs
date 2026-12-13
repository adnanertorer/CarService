namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockUnitDto(string Code, string Label, decimal Step, string BaseCode, decimal ToBaseFactor);
