using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands.CreateStockItem;

public sealed record CreateStockItemCommand(StockItemInput Input) : IRequest<Response<Guid>>;

public sealed class CreateStockItemCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<CreateStockItemCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(CreateStockItemCommand request, CancellationToken cancellationToken)
    {
        return await StockItemWrite.SaveAsync(unitOfWork.Stock, null, request.Input, cancellationToken);
    }
}
