namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record HistoricalPurchasePaymentInput(Guid RequestId, Guid CashAccountId, DateOnly PaymentDate, string? Description);
