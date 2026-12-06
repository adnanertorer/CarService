using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Customers.Dtos;
using Poseidon.Core.Application.Requests;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Repositories.Paging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Customers.Queries.GetList;

public record GetCustomerListQuery(PageRequest PageRequest, string? Search) : IRequest<Response<Paginate<CustomerDto>>>;

public class GetCustomerListQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetCustomerListQuery, Response<Paginate<CustomerDto>>>
{
    public async Task<Response<Paginate<CustomerDto>>> Handle(GetCustomerListQuery request, CancellationToken cancellationToken)
    {
        var query = unitOfWork.Customers.GetActive();

        if (!string.IsNullOrWhiteSpace(request.Search)) 
            query = query.Where(i => i.Name.Contains(request.Search) || i.Surname.Contains(request.Search) || i.Phone.Contains(request.Search));

        var result = await query
            .Select(g => new CustomerDto
            {
                Address = g.Address,
                TenantId = g.TenantId,
                Email = g.Email,
                Id = g.Id,
                IsActive = g.IsActive,
                Name = g.Name,
                Phone = g.Phone,
                Surname = g.Surname,
                TaxNumber = g.TaxNumber,
                TaxOffice = g.TaxOffice,
                DistrictId = g.DistrictId,
                CityId = g.CityId,
                City = g.City != null ? new CityModel
                {
                    Id = g.City.Id,
                    Name = g.City.Name
                } : null,
                District = g.District != null ? new DistrictModel
                {
                    Id = g.District.Id,
                    Name = g.District.Name
                } : null
            })
            .OrderBy(x => x.Name)
            .ToPaginateAsync(request.PageRequest.PageIndex, request.PageRequest.PageSize, cancellationToken);

        return Response<Paginate<CustomerDto>>.Success(result);
    }
}