using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Domain.Entities;

public sealed record ServiceInvoice(DateOnly Date, string? VehiclePlate, InvoiceParty Seller, InvoiceParty Buyer,
    ServiceInvoiceVatRate? VatRate, bool VatIncluded, IReadOnlyList<ServiceInvoiceLine> Lines)
{
    public decimal NetAmount => Lines.Sum(line => line.NetAmount);
    public decimal VatAmount => Lines.Sum(line => line.VatAmount);
    public decimal Total => NetAmount + VatAmount;
}

public sealed record InvoiceParty(string Name, string? Address, string? District, string? City,
    string? TaxOffice, string? TaxNumber, string? Phone, string? Email);

public sealed record ServiceInvoiceLine(string Description, decimal NetAmount, decimal VatAmount,
    Guid? ServiceItemId = null, ServiceInvoiceVatRate? VatRate = null, ServiceInvoiceMaterial? Material = null)
{
    public decimal Total => NetAmount + VatAmount;

    public static ServiceInvoiceLine FromPrice(Guid serviceItemId, string description, decimal price, ServiceInvoiceVatRate rate, bool vatIncluded)
    {
        var fraction = (int)rate / 100m;
        var net = vatIncluded ? decimal.Round(price / (1 + fraction), 2, MidpointRounding.AwayFromZero) : price;
        var vat = vatIncluded ? price - net : decimal.Round(net * fraction, 2, MidpointRounding.AwayFromZero);
        return new(description, net, vat, serviceItemId, rate);
    }
}

public sealed record ServiceInvoiceMaterial(string Name, string? Brand, decimal? Quantity, string? Unit)
{
    public static ServiceInvoiceMaterial? FromService(SubService service)
    {
        if (string.IsNullOrWhiteSpace(service.Material))
            return null;

        var unit = StockUnits.Find(service.StockUsageUnit ?? service.StockUnit);
        return new(service.Material, service.MaterialBrand, service.StockQuantity / (unit?.ToBaseFactor ?? 1m),
            unit?.Code ?? service.StockUnit);
    }
}
