using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands.ReceiveStockPurchase;

public sealed record ReceiveStockPurchaseCommand(Guid StockItemId, StockPurchaseInput Input) : IRequest<Response<Guid>>;

public sealed class ReceiveStockPurchaseCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<ReceiveStockPurchaseCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(ReceiveStockPurchaseCommand request, CancellationToken cancellationToken)
    {
        var note = request.Input.Description?.Trim();
        var input = request.Input with
        {
            Description = string.IsNullOrEmpty(note) ? null : note,
            SupplierInvoiceNumber = string.IsNullOrWhiteSpace(request.Input.SupplierInvoiceNumber)
                ? null : request.Input.SupplierInvoiceNumber.Trim()
        };
        var error = await unitOfWork.Stock.ReceivePackagesAsync(request.StockItemId, input, cancellationToken);
        return error is null ? Response<Guid>.Success(request.StockItemId) : Response<Guid>.Fail(error);
    }
}
