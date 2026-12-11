using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockPurchaseInvoice;

public sealed record GetStockPurchaseInvoiceQuery(Guid PurchaseId) : IRequest<Response<StockPurchaseInvoiceDto>>;

public sealed class GetStockPurchaseInvoiceQueryHandler(IUnitOfWork unitOfWork) :
    IRequestHandler<GetStockPurchaseInvoiceQuery, Response<StockPurchaseInvoiceDto>>
{
    public async Task<Response<StockPurchaseInvoiceDto>> Handle(GetStockPurchaseInvoiceQuery request, CancellationToken ct)
    {
        var invoice = await unitOfWork.Stock.GetPurchaseInvoiceAsync(request.PurchaseId, ct);
        return invoice is null ? Response<StockPurchaseInvoiceDto>.Fail(BusinessExceptionMessages.PurchaseNotFound)
            : Response<StockPurchaseInvoiceDto>.Success(invoice);
    }
}
