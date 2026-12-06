using Adoroid.CarService.Application.Common.Abstractions;
using Poseidon.Core.Contracts.Tenancy;
using Adoroid.CarService.Application.Common.Abstractions.Caching;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Customers.Dtos;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Customers.Queries.GetAllBasicInfos;

public record GetAllBasicInfoCustomersQuery: IRequest<Response<List<CustomerBasicInfoDto>>>;

public class GetAllCustomersQueryHandler(IUnitOfWork unitOfWork, ICurrentTenantProvider<Guid> currentTenantProvider, ICacheService cacheService) : IRequestHandler<GetAllBasicInfoCustomersQuery, Response<List<CustomerBasicInfoDto>>>
{
    public async Task<Response<List<CustomerBasicInfoDto>>> Handle(GetAllBasicInfoCustomersQuery request, CancellationToken cancellationToken)
    {
        var tenantId = currentTenantProvider.RequireTenantId();
        var redisKeyPrefix = $"customers-basic-info:{tenantId}";

        var list = await cacheService.GetOrSetListAsync<List<CustomerBasicInfoDto>>(redisKeyPrefix,
            async () =>
            {
                var query = unitOfWork.Customers.GetBasicInfo();

                return await query
                    .ToListAsync(cancellationToken);

            }, TimeSpan.FromHours(2));

        return Response<List<CustomerBasicInfoDto>>.Success(list);
    }
}
