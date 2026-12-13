using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Queries.GetStockReturnInvoice;

public sealed record GetStockReturnInvoiceQuery(Guid PurchaseId, Guid ReturnId) : IRequest<Response<StockReturnInvoiceDto>>;

public sealed class GetStockReturnInvoiceQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetStockReturnInvoiceQuery, Response<StockReturnInvoiceDto>>
{
    public async Task<Response<StockReturnInvoiceDto>> Handle(GetStockReturnInvoiceQuery request, CancellationToken ct)
    {
        var invoice = await unitOfWork.Stock.GetReturnInvoiceAsync(request.PurchaseId, request.ReturnId, ct);
        return invoice is null ? Response<StockReturnInvoiceDto>.Fail(BusinessExceptionMessages.StockReturnNotFound)
            : Response<StockReturnInvoiceDto>.Success(invoice);
    }
}
