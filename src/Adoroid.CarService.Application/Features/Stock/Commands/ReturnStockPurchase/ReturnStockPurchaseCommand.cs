using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands.ReturnStockPurchase;

public sealed record ReturnStockPurchaseCommand(Guid PurchaseId, StockReturnInput Input) : IRequest<Response<Guid>>;

public sealed class ReturnStockPurchaseCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<ReturnStockPurchaseCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(ReturnStockPurchaseCommand request, CancellationToken ct)
    {
        var input = request.Input with { Note = string.IsNullOrWhiteSpace(request.Input.Note) ? null : request.Input.Note.Trim() };
        var error = await unitOfWork.Stock.ReturnPurchaseAsync(request.PurchaseId, input, ct);
        return error is null ? Response<Guid>.Success(input.RequestId) : Response<Guid>.Fail(error);
    }
}
