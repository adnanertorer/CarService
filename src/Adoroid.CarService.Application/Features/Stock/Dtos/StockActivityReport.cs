namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockActivityReport(List<StockActivityPurchase> Purchases, List<StockUsageRow> Usage,
    bool HasMorePurchases, bool HasMoreUsage, decimal CompletedGrossMargin, int UncostedCompletedUses);
