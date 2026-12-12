using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Domain.Entities;

namespace Adoroid.CarService.Application.Features.MainServices.Dtos;

public sealed record ServiceInvoiceInput(ServiceInvoiceVatRate? VatRate, bool? VatIncluded,
    IReadOnlyList<ServiceInvoiceLineInput>? Lines = null)
{
    public bool Matches(ServiceInvoice invoice)
    {
        if (invoice.VatIncluded != VatIncluded)
            return false;

        if (Lines is null)
            return invoice.VatRate == VatRate;

        var rates = Lines.ToDictionary(line => line.ServiceItemId, line => line.VatRate);
        return invoice.Lines.Count == rates.Count && invoice.Lines.All(line =>
            line.ServiceItemId is Guid id && rates.TryGetValue(id, out var rate) && rate == line.VatRate);
    }
}

public sealed record ServiceInvoiceLineInput(Guid ServiceItemId, ServiceInvoiceVatRate VatRate);
