using Adoroid.CarService.API.Extensions;
using Adoroid.CarService.Application.Features.CashAccounts.Commands.CollectServicePayment;
using Adoroid.CarService.Application.Features.CashAccounts.Commands.Create;
using Adoroid.CarService.Application.Features.CashAccounts.Commands.DepositToCash;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Application.Features.CashAccounts.Queries.GetCashAccounts;
using Adoroid.CarService.Application.Features.CashAccounts.Queries.GetCashStatement;
using Adoroid.CarService.Application.Features.CashAccounts.Queries.GetServiceCollection;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.API.Endpoints;

internal static class CashAccountEndpointsMap
{
    public static void MapCashAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/cash").RequireAuthorization();
        group.MapPoseidonCommand<CreateCashAccountCommand, CashAccountDto>("/accounts");
        group.MapPoseidonCommand<DepositToCashAccountCommand, Guid>("/deposits");

        group.MapGet("/accounts", (IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetCashAccountsQuery(), ct));
        group.MapGet("/statement", (Guid? accountId, DateOnly? from, DateOnly? to, int? page, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetCashStatementQuery(accountId, from, to, page ?? 1), ct));

        group.MapGet("/services/{id:guid}/collection", (Guid id, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new GetServiceCollectionQuery(id), ct));
        group.MapPost("/services/{id:guid}/collection", (Guid id, ServiceCollectionInput input, IMediator mediator, CancellationToken ct) =>
            mediator.SendForDataAsync(new CollectServicePaymentCommand(id, input), ct, noContent: true));
    }
}
