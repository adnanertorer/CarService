using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.MainServices.Dtos;
using Adoroid.CarService.Application.Features.MainServices.ExceptionMessages;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.MainServices.Queries.GetServiceInvoiceItems;

public sealed record GetServiceInvoiceItemsQuery(Guid ServiceId) : IRequest<Response<IReadOnlyList<ServiceInvoiceItemDto>>>;

public sealed class GetServiceInvoiceItemsQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetServiceInvoiceItemsQuery, Response<IReadOnlyList<ServiceInvoiceItemDto>>>
{
    public async Task<Response<IReadOnlyList<ServiceInvoiceItemDto>>> Handle(GetServiceInvoiceItemsQuery request, CancellationToken cancellationToken)
    {
        var service = await unitOfWork.MainServices.GetAsync(item => item.Id == request.ServiceId, cancellationToken: cancellationToken);
        if (service is null)
            return Response<IReadOnlyList<ServiceInvoiceItemDto>>.Fail(BusinessExceptionMessages.NotFound);

        var items = await unitOfWork.SubServices.GetListByMainServiceIdAsync(service.Id, true, cancellationToken);
        return Response<IReadOnlyList<ServiceInvoiceItemDto>>.Success(items.OrderBy(item => item.OperationDate).ThenBy(item => item.Id)
            .Select(item => new ServiceInvoiceItemDto(item.Id, item.Operation, item.Cost - (item.Discount ?? 0))).ToList());
    }
}
