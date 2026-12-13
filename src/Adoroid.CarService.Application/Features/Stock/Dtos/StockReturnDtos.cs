namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockReturnInput(Guid RequestId, decimal Quantity, string? Note);

public sealed record StockReturnDto(Guid Id, decimal Quantity, DateOnly InvoiceDate, decimal NetAmount, decimal VatAmount, string? Note);

public sealed record StockReturnInvoiceDto(string Number, StockReturnDto Return, StockPurchaseInvoiceDto Purchase);
