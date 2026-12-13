using Adoroid.CarService.API.Extensions;
using Adoroid.CarService.Application.Features.Stock.Commands.CreateStockCategory;
using Adoroid.CarService.Application.Features.Stock.Commands.CreateStockItem;
using Adoroid.CarService.Application.Features.Stock.Commands.ReceiveStockPurchase;
using Adoroid.CarService.Application.Features.Stock.Commands.ReturnStockPurchase;
using Adoroid.CarService.Application.Features.Stock.Commands.RefundStockReturn;
using Adoroid.CarService.Application.Features.Stock.Commands.PostHistoricalPurchasePayment;
using Adoroid.CarService.Application.Features.Stock.Commands.UpdateStockCategory;
using Adoroid.CarService.Application.Features.Stock.Commands.UpdateStockItem;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockActivity;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockCategories;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockItems;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockPurchases;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockPurchaseInvoice;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockSuppliers;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockUnits;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockReturns;
using Adoroid.CarService.Application.Features.Stock.Queries.GetStockReturnInvoice;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.API.Endpoints;

internal static class StockEndpointsMap
{
    public static void MapStockEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/stock").RequireAuthorization();
        group.MapGet("/units", (IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockUnitsQuery(), ct));

        group.MapGet("/categories", (IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockCategoriesQuery(), ct));
        group.MapPost("/categories", (StockCategoryInput input, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new CreateStockCategoryCommand(input), ct, noContent: true));
        group.MapPut("/categories/{id:guid}", (Guid id, StockCategoryInput input, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new UpdateStockCategoryCommand(id, input), ct, noContent: true));

        group.MapGet("/suppliers", (IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockSuppliersQuery(), ct));
        group.MapGet("/items", (Guid? categoryId, string? q, int? page, bool? sellableOnly, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockItemsQuery(categoryId, q, page ?? 1, sellableOnly == true), ct));
        group.MapPost("/items", (StockItemInput input, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new CreateStockItemCommand(input), ct, noContent: true));
        group.MapPut("/items/{id:guid}", (Guid id, StockItemInput input, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new UpdateStockItemCommand(id, input), ct, noContent: true));

        group.MapGet("/items/{id:guid}/purchases", (Guid id, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockPurchasesQuery(id), ct));
        group.MapPost("/items/{id:guid}/purchases", (Guid id, StockPurchaseInput input, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new ReceiveStockPurchaseCommand(id, input), ct, noContent: true));
        group.MapGet("/purchases/{id:guid}/invoice", (Guid id, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockPurchaseInvoiceQuery(id), ct));
        group.MapGet("/purchases/{id:guid}/returns", (Guid id, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockReturnsQuery(id), ct));
        group.MapPost("/purchases/{id:guid}/returns", (Guid id, StockReturnInput input, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new ReturnStockPurchaseCommand(id, input), ct, noContent: true));
        group.MapPost("/purchases/{id:guid}/returns/{returnId:guid}/refund", (Guid id, Guid returnId, StockReturnRefundInput input,
            IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new RefundStockReturnCommand(id, returnId, input), ct, noContent: true));
        group.MapGet("/purchases/{id:guid}/returns/{returnId:guid}/invoice", (Guid id, Guid returnId, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockReturnInvoiceQuery(id, returnId), ct));
        group.MapPost("/purchases/{id:guid}/payment", (Guid id, HistoricalPurchasePaymentInput input, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new PostHistoricalPurchasePaymentCommand(id, input), ct, noContent: true));
        group.MapGet("/activity", (DateOnly? from, DateOnly? to, int? page, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetStockActivityQuery(from, to, page ?? 1), ct));
    }
}
