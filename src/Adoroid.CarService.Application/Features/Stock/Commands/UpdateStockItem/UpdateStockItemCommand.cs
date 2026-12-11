using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands.UpdateStockItem;

public sealed record UpdateStockItemCommand(Guid Id, StockItemInput Input) : IRequest<Response<Guid>>;

public sealed class UpdateStockItemCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<UpdateStockItemCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(UpdateStockItemCommand request, CancellationToken cancellationToken)
    {
        return await StockItemWrite.SaveAsync(unitOfWork.Stock, request.Id, request.Input, cancellationToken);
    }
}
