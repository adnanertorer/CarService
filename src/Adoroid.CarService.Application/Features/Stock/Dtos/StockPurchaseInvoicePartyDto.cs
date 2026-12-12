namespace Adoroid.CarService.Application.Features.Stock.Dtos;

public sealed record StockPurchaseInvoicePartyDto(string Name, string? Address, string? District, string? City,
    string? TaxOffice, string? TaxNumber, string? Phone, string? Email);
