using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Dtos.Filters;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.MainServices.Dtos;
using Adoroid.CarService.Application.Features.MainServices.MapperExtensions;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Repositories.Paging;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.MainServices.Queries.GetList;


public record GetListMainServiceQuery(MainFilterRequestModel FilterRequest)
    : IRequest<Response<Paginate<MainServiceDto>>>;

public class GetListMainServiceQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetListMainServiceQuery, Response<Paginate<MainServiceDto>>>
{
    public async Task<Response<Paginate<MainServiceDto>>> Handle(GetListMainServiceQuery request, CancellationToken cancellationToken)
    {
        var query = unitOfWork.MainServices.GetWithVehicle(asNoTracking: true);

        if (request.FilterRequest.StartDate.HasValue && request.FilterRequest.EndDate.HasValue)
        {
            query = query.WhereTwoDateIsBetween(
                i => i.ServiceDate,
                request.FilterRequest.StartDate.Value.Date,
                request.FilterRequest.EndDate.Value.Date.AddDays(1));
        }
        else if (request.FilterRequest.StartDate.HasValue)
        {
            query = query.WhereDateIsBetween(i => i.ServiceDate, request.FilterRequest.StartDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.FilterRequest.Search))
        {
            var search = request.FilterRequest.Search;
            query = query.Where(i =>
                i.Vehicle!.Brand.Contains(search) ||
                i.Vehicle!.Model.Contains(search) ||
                i.Vehicle!.Plate.Contains(search));
        }

        var list = await query
            .OrderByDescending(i => i.ServiceDate)
            .Select(i => i.FromEntity()).ToListAsync(cancellationToken);

        return Response<Paginate<MainServiceDto>>.Success(list.AsQueryable().ToPaginate(request.FilterRequest.PageRequest.PageIndex, request.FilterRequest.PageRequest.PageSize));
    }
}
