using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Domain.Entities;

public sealed record StockUnitDefinition(StockUnit Unit, string Code, string Label, decimal Step, StockUnit BaseUnit, decimal ToBaseFactor);

public static class StockUnits
{
    public static IReadOnlyList<StockUnitDefinition> Definitions { get; } = Array.AsReadOnly<StockUnitDefinition>(
    [
        new(StockUnit.Piece, "adet", "Adet", 1m, StockUnit.Piece, 1m),
        new(StockUnit.Set, "takım", "Takım", 1m, StockUnit.Set, 1m),
        new(StockUnit.Litre, "litre", "Litre", 0.001m, StockUnit.Litre, 1m),
        new(StockUnit.Kilogram, "kg", "Kilogram", 0.001m, StockUnit.Kilogram, 1m),
        new(StockUnit.Metre, "metre", "Metre", 0.001m, StockUnit.Metre, 1m),
        new(StockUnit.Centilitre, "cl", "Santilitre (cL)", 0.1m, StockUnit.Litre, 0.01m),
        new(StockUnit.Millilitre, "ml", "Mililitre (mL)", 1m, StockUnit.Litre, 0.001m)
    ]);

    public static StockUnitDefinition? Find(string? code) => Definitions.FirstOrDefault(unit => unit.Code == code);

    public static decimal? ToStockQuantity(string? stockCode, string? usageCode, decimal? quantity)
    {
        var stockUnit = Find(stockCode);
        var usageUnit = Find(usageCode ?? stockCode);
        if (stockUnit is null || usageUnit?.BaseUnit != stockUnit.Unit || quantity is not decimal entered ||
            entered <= 0 || entered > 999_999_999_999.999m / usageUnit.ToBaseFactor || entered % usageUnit.Step != 0)
            return null;

        return entered * usageUnit.ToBaseFactor;
    }
}
