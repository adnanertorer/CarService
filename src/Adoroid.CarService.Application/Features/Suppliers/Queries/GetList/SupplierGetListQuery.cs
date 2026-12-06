using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.Suppliers.Dtos;
using Adoroid.CarService.Application.Features.Suppliers.MapperExtensions;
using Poseidon.Core.Application.Requests;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Repositories.Paging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Suppliers.Queries.GetList;

public record SupplierGetListQuery(PageRequest PageRequest, string? Search) : IRequest<Response<Paginate<SupplierDto>>>;

public class SupplierGetListQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<SupplierGetListQuery, Response<Paginate<SupplierDto>>>
{
    public async Task<Response<Paginate<SupplierDto>>> Handle(SupplierGetListQuery request, CancellationToken cancellationToken)
    {
        var query = unitOfWork.Suppliers.GetAll(cancellationToken);

        if(!string.IsNullOrEmpty(request.Search))
            query = query.Where(i => i.ContactName.Contains(request.Search) || i.Name.Contains(request.Search)
            || i.PhoneNumber.Contains(request.Search));

        var result = await query.OrderBy(i => i.Name)
            .Select(i => i.FromEntity())
            .ToPaginateAsync(request.PageRequest.PageIndex, request.PageRequest.PageSize, cancellationToken);

        return Response<Paginate<SupplierDto>>.Success(result);
    }
}
