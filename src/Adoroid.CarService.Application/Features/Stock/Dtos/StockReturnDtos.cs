namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockReturnInput(Guid RequestId, decimal Quantity, string? Note, Guid? RefundCashAccountId = null);

public sealed record StockReturnDto(Guid Id, decimal Quantity, DateOnly InvoiceDate, decimal NetAmount, decimal VatAmount,
    string? Note, bool Refunded = false);

public sealed record StockReturnRefundInput(Guid RequestId, Guid CashAccountId);

public sealed record StockReturnInvoiceDto(string Number, StockReturnDto Return, StockPurchaseInvoiceDto Purchase);
