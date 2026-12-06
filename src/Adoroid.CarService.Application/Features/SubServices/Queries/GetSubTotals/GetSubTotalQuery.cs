using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.SubServices.Dtos;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.SubServices.Queries.GetSubTotals;


public record GetSubTotalQuery(Guid MainServiceId) : IRequest<Response<SubTotalModel>>;

public class GetSubTotalQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetSubTotalQuery, Response<SubTotalModel>>
{
    public async Task<Response<SubTotalModel>> Handle(GetSubTotalQuery request, CancellationToken cancellationToken)
    {
        var totalCost = await unitOfWork.SubServices.GetTotalCost(request.MainServiceId, cancellationToken);

        var subTotal = new SubTotalModel
        {
            TotalCost = totalCost.Item2 ?? 0m,
            TotalDiscount = totalCost.Item3 ?? 0m,
            TotalPrice = totalCost.Item4 ?? 0m,
            TotalMaterialCost = totalCost.Item1 ?? 0m
        };
        return Response<SubTotalModel>.Success(subTotal);
    }
}
