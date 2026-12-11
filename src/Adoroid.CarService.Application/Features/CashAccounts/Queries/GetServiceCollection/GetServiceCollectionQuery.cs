using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts.Queries.GetServiceCollection;

public sealed record GetServiceCollectionQuery(Guid ServiceId) : IRequest<Response<ServiceCollectionDto>>;

public sealed class GetServiceCollectionQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetServiceCollectionQuery, Response<ServiceCollectionDto>>
{
    public async Task<Response<ServiceCollectionDto>> Handle(GetServiceCollectionQuery request, CancellationToken cancellationToken)
    {
        var collection = await unitOfWork.CashAccounts.GetCollectionAsync(request.ServiceId, cancellationToken);
        return collection is null
            ? Response<ServiceCollectionDto>.Fail(BusinessExceptionMessages.ServiceNotFound, statusCode: 404)
            : Response<ServiceCollectionDto>.Success(collection);
    }
}
