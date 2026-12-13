using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Features.MainServices.Dtos;

public sealed record ServiceInvoiceDto(string Number, DateOnly Date, string? VehiclePlate, ServiceInvoicePartyDto Seller,
    ServiceInvoicePartyDto Buyer, ServiceInvoiceVatRate? VatRate, bool VatIncluded, IReadOnlyList<ServiceInvoiceLineDto> Lines,
    decimal NetAmount, decimal VatAmount, decimal Total, IReadOnlyList<ServiceInvoiceVatTotalDto> VatTotals);

public sealed record ServiceInvoicePartyDto(string Name, string? Address, string? District, string? City,
    string? TaxOffice, string? TaxNumber, string? Phone, string? Email);

public sealed record ServiceInvoiceLineDto(string Description, decimal NetAmount, decimal VatAmount, decimal Total,
    ServiceInvoiceVatRate? VatRate, ServiceInvoiceMaterialDto? Material);

public sealed record ServiceInvoiceMaterialDto(string Name, string? Brand, decimal? Quantity, string? Unit);

public sealed record ServiceInvoiceVatTotalDto(ServiceInvoiceVatRate VatRate, decimal VatAmount);
