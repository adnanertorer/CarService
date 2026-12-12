using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.MainServices.Dtos;
using Adoroid.CarService.Application.Features.MainServices.ExceptionMessages;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.MainServices.Queries.GetServiceInvoice;

public sealed record GetServiceInvoiceQuery(Guid ServiceId) : IRequest<Response<ServiceInvoiceDto>>;

public sealed class GetServiceInvoiceQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetServiceInvoiceQuery, Response<ServiceInvoiceDto>>
{
    public async Task<Response<ServiceInvoiceDto>> Handle(GetServiceInvoiceQuery request, CancellationToken cancellationToken)
    {
        var service = await unitOfWork.MainServices.GetAsync(item => item.Id == request.ServiceId, cancellationToken: cancellationToken);
        if (service?.Invoice is not { } invoice)
            return Response<ServiceInvoiceDto>.Fail(BusinessExceptionMessages.InvoiceNotFound);

        var lines = invoice.Lines.Select(line => new ServiceInvoiceLineDto(line.Description, line.NetAmount, line.VatAmount,
            line.Total, line.VatRate ?? invoice.VatRate)).ToList();
        var vatTotals = lines.Where(line => line.VatRate.HasValue).GroupBy(line => line.VatRate!.Value).OrderBy(group => group.Key)
            .Select(group => new ServiceInvoiceVatTotalDto(group.Key, group.Sum(line => line.VatAmount))).ToList();
        return Response<ServiceInvoiceDto>.Success(new ServiceInvoiceDto($"HIZ-{service.Id:N}", invoice.Date, invoice.VehiclePlate,
            MapParty(invoice.Seller), MapParty(invoice.Buyer), invoice.VatRate, invoice.VatIncluded,
            lines, invoice.NetAmount, invoice.VatAmount, invoice.Total, vatTotals));
    }

    private static ServiceInvoicePartyDto MapParty(InvoiceParty party) =>
        new(party.Name, party.Address, party.District, party.City, party.TaxOffice, party.TaxNumber, party.Phone, party.Email);
}
