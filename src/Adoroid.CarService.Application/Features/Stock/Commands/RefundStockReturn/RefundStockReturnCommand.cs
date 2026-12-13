using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands.RefundStockReturn;

public sealed record RefundStockReturnCommand(Guid PurchaseId, Guid ReturnId, StockReturnRefundInput Input) : IRequest<Response<Guid>>;

public sealed class RefundStockReturnCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<RefundStockReturnCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(RefundStockReturnCommand request, CancellationToken ct)
    {
        var error = await unitOfWork.Stock.RefundPurchaseReturnAsync(request.PurchaseId, request.ReturnId, request.Input, ct);
        return error is null ? Response<Guid>.Success(request.ReturnId) : Response<Guid>.Fail(error);
    }
}
