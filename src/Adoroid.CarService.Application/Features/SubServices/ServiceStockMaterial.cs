using Adoroid.CarService.Application.Features.Stock.Abstracts;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Features.SubServices.ExceptionMessages;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Features.SubServices;

internal static class ServiceStockMaterial
{
    private const decimal MaxAmount = 9_999_999_999_999_999.99m;

    public static async Task<string?> ApplyAsync(SubService service, Guid itemId, decimal? requestedQuantity,
        IStockRepository stock, CancellationToken ct, bool deductExistingStock = false, string? requestedUnit = null)
    {
        var isExisting = service.StockItemId == itemId;
        var item = isExisting ? null : await stock.GetSellableItemAsync(itemId, ct);
        var unit = isExisting ? service.StockUnit : item?.Unit;
        var price = isExisting ? service.StockSaleUnitPrice : item?.SaleUnitPrice;
        if (unit is null || price is null)
            return BusinessExceptionMessages.NotSellable;

        var quantity = requestedQuantity ?? (requestedUnit is null && isExisting ? service.StockQuantity : null);
        if (StockUnits.ToStockQuantity(unit, requestedUnit, quantity) is not decimal amount)
            return BusinessExceptionMessages.InvalidUsageQuantity;

        var isLitre = StockUnits.Find(unit)?.Unit == StockUnit.Litre;
        var rawTotal = price.Value * amount;
        if (rawTotal > MaxAmount)
            return BusinessExceptionMessages.UsageTotalLimitExceeded;

        var preserveUntracked = isExisting && service.StockPurchaseCost is null &&
            (isLitre || !deductExistingStock);
        decimal? purchaseUnitPrice = null;
        StockUsageResult usage;
        var usesBatches = isLitre || item?.TracksPackages == true ||
            (isExisting && !preserveUntracked && service.StockPurchaseUnitPrice is null &&
                await stock.IsBatchTrackedAsync(itemId, ct));
        if (usesBatches)
        {
            if (!isExisting && service.StockPurchaseUnitPrice.HasValue)
            {
                var restoreError = await RestoreAsync(service, stock, ct);
                if (restoreError is not null)
                    return restoreError;
            }

            usage = await stock.AdjustUsageAsync(service.Id, itemId, amount, preserveUntracked, ct);
        }
        else
        {
            if (!isExisting)
            {
                var restoreError = await RestoreAsync(service, stock, ct);
                if (restoreError is not null)
                    return restoreError;
            }

            if (!preserveUntracked)
            {
                var previousAmount = isExisting && service.StockPurchaseUnitPrice.HasValue
                    ? service.StockQuantity.GetValueOrDefault()
                    : 0m;
                var directUsage = await stock.AdjustQuantityAsync(itemId, unit, amount - previousAmount, ct);
                if (directUsage.Error is not null)
                    return directUsage.Error;

                purchaseUnitPrice = (isExisting ? service.StockPurchaseUnitPrice : null) ?? directUsage.PurchaseUnitPrice;
                if (purchaseUnitPrice is null)
                    return BusinessExceptionMessages.UnitPurchasePriceRequired;
            }

            var purchaseCost = purchaseUnitPrice * amount;
            if (purchaseCost > MaxAmount)
                return BusinessExceptionMessages.UsagePurchaseLimitExceeded;

            usage = new(purchaseCost is decimal cost ? decimal.Round(cost, 2, MidpointRounding.AwayFromZero) : null);
        }

        if (usage.Error is not null)
            return usage.Error;

        if (item is not null)
        {
            service.Material = string.IsNullOrWhiteSpace(item.Code) ? item.Name : $"{item.Name} · {item.Code}";
            service.MaterialBrand = item.Brand;
            service.SupplierId = usesBatches ? null : item.SupplierId;
        }

        service.StockItemId = itemId;
        service.StockQuantity = amount;
        service.StockUnit = unit;
        service.StockUsageUnit = requestedUnit ?? (isExisting ? service.StockUsageUnit : null) ?? unit;
        service.StockSaleUnitPrice = price;
        service.StockPurchaseCost = usage.PurchaseCost;
        service.StockPurchaseUnitPrice = purchaseUnitPrice;
        service.MaterialCost = decimal.Round(rawTotal, 2, MidpointRounding.AwayFromZero);
        return null;
    }

    public static async Task<string?> RestoreAsync(SubService service, IStockRepository stock, CancellationToken ct)
    {
        if (service.StockPurchaseUnitPrice.HasValue && service.StockItemId is Guid itemId &&
            service.StockUnit is string unit && service.StockQuantity is decimal amount)
            return (await stock.AdjustQuantityAsync(itemId, unit, -amount, ct)).Error;

        if (service.StockPurchaseCost is null)
            return null;

        return (await stock.AdjustUsageAsync(service.Id, null, 0, false, ct)).Error;
    }
}
