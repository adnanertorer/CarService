using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.UserToCompanies.Dtos;
using Adoroid.CarService.Application.Features.UserToCompanies.MappingExtensions;
using Poseidon.Core.Application.Requests;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Repositories.Paging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.UserToCompanies.Queries.GetList;

public record GetListUserToCompanyQuery(PageRequest PageRequest)
    : IRequest<Response<Paginate<UserToCompanyDto>>>;

public class GetListUserToCompanyQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetListUserToCompanyQuery, Response<Paginate<UserToCompanyDto>>>
{
    public async Task<Response<Paginate<UserToCompanyDto>>> Handle(GetListUserToCompanyQuery request, CancellationToken cancellationToken)
    {
        var query = unitOfWork.UserToCompanies.GetQueryable();

            var result = await query
                .OrderByDescending(i => i.CreatedAt)
                .Select(i => i.FromEntity())
                .ToPaginateAsync(request.PageRequest.PageIndex, request.PageRequest.PageSize, cancellationToken);

        return Response<Paginate<UserToCompanyDto>>.Success(result);
    }
}

