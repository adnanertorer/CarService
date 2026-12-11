using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands.PostHistoricalPurchasePayment;

public sealed record PostHistoricalPurchasePaymentCommand(Guid PurchaseId, HistoricalPurchasePaymentInput Input) : IRequest<Response<Guid>>;

public sealed class PostHistoricalPurchasePaymentCommandHandler(IUnitOfWork unitOfWork) :
    IRequestHandler<PostHistoricalPurchasePaymentCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(PostHistoricalPurchasePaymentCommand request, CancellationToken ct)
    {
        var input = request.Input with { Description = request.Input.Description?.Trim() };
        var error = await unitOfWork.Stock.PostHistoricalPurchasePaymentAsync(request.PurchaseId, input, ct);
        return error is null ? Response<Guid>.Success(request.PurchaseId) : Response<Guid>.Fail(error);
    }
}
