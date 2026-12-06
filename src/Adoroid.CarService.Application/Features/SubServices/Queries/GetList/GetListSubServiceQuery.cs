using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.SubServices.Dtos;
using Adoroid.CarService.Application.Features.SubServices.MapperExtensions;
using Poseidon.Core.Application.Requests;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Repositories.Paging;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.SubServices.Queries.GetList;

public record GetListSubServiceQuery(PageRequest PageRequest, Guid MainServiceId) : IRequest<Response<Paginate<SubServiceDto>>>;

public record GetListSubServiceQueryHandler(PageRequest PageRequest, string? Search)
    : IRequest<Response<Paginate<SubServiceDto>>>;

public class GetEntityListQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetListSubServiceQuery, Response<Paginate<SubServiceDto>>>
{
  
    public async Task<Response<Paginate<SubServiceDto>>> Handle(GetListSubServiceQuery request, CancellationToken cancellationToken)
    {

        var query = unitOfWork.SubServices.GetListByMainServiceIdWithDetails(request.MainServiceId, true);

        var list = await query
            .OrderByDescending(i => i.OperationDate)
            .Select(i => i.FromEntity()).ToListAsync(cancellationToken);

        return Response<Paginate<SubServiceDto>>.Success(list.AsQueryable().ToPaginate(request.PageRequest.PageIndex, request.PageRequest.PageSize));
    }
}
