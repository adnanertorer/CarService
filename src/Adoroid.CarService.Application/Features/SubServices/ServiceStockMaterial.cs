using Adoroid.CarService.Application.Features.Stock;
using Adoroid.CarService.Domain.Entities;

namespace Adoroid.CarService.Application.Features.SubServices;

internal static class ServiceStockMaterial
{
    private const decimal MaxAmount = 9_999_999_999_999_999.99m;

    public static async Task<string?> ApplyAsync(SubService service, Guid itemId, decimal? requestedQuantity,
        IStockRepository stock, CancellationToken ct)
    {
        var isExisting = service.StockItemId == itemId;
        var item = isExisting ? null : await stock.GetSellableItemAsync(itemId, ct);
        var unit = isExisting ? service.StockUnit : item?.Unit;
        var price = isExisting ? service.StockSaleUnitPrice : item?.SaleUnitPrice;
        if (unit is null || price is null)
            return "Satışa açık stok malzemesi bulunamadı.";

        var quantity = requestedQuantity ?? (isExisting ? service.StockQuantity : null);
        if (quantity is not decimal amount || amount <= 0 || amount > 999_999_999_999.999m ||
            decimal.Round(amount, 3) != amount || (unit is "adet" or "takım" && decimal.Truncate(amount) != amount))
            return "Kullanılan malzeme için birime uygun, sıfırdan büyük bir miktar girin.";

        var rawTotal = price.Value * amount;
        if (rawTotal > MaxAmount)
            return "Kullanılan malzemenin toplam tutarı kayıt sınırını aşıyor.";

        if (item is not null)
        {
            service.Material = string.IsNullOrWhiteSpace(item.Code) ? item.Name : $"{item.Name} · {item.Code}";
            service.MaterialBrand = item.Brand;
            service.SupplierId = item.SupplierId;
        }

        service.StockItemId = itemId;
        service.StockQuantity = amount;
        service.StockUnit = unit;
        service.StockSaleUnitPrice = price;
        service.MaterialCost = decimal.Round(rawTotal, 2, MidpointRounding.AwayFromZero);
        return null;
    }
}
