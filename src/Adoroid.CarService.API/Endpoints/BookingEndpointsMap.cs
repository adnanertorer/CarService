using Adoroid.CarService.API.Extensions;
using Adoroid.CarService.Application.Features.Bookings.Commands.Create;
using Adoroid.CarService.Application.Features.Bookings.Commands.Delete;
using Adoroid.CarService.Application.Features.Bookings.Commands.Update;
using Adoroid.CarService.Application.Features.Bookings.Dtos;
using Adoroid.CarService.Application.Features.Bookings.Qeries.GetTenantBookings;
using Adoroid.CarService.Application.Features.Bookings.Qeries.GetByMobileUserIdQuery;
using Poseidon.Core.Application.Requests;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Extensions;

namespace Adoroid.CarService.API.Endpoints;

public static class BookingEndpointsMap
{
    private const string apiPath = "/api/booking";
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder builder)
    {
        builder.MapPoseidonCommand<CreateBookingCommand, BookingDto>(apiPath, "POST").RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes(["MobileUser"]).RequireAuthenticatedUser());

        builder.MapPoseidonCommand<ApproveBookingCommand, BookingDto>(apiPath, "PUT")
            .RequireAuthorization();

        builder.MapDelete(apiPath + "/{id}", async (string id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(id, out var guid))
                return Results.BadRequest("Invalid booking id.");

            var result = await mediator.Send(new DeleteBookingCommand(guid), cancellationToken);
            return result.ToResult();

        }).RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes(["MobileUser"]).RequireAuthenticatedUser());

        builder.MapGet(apiPath + "/get-by-company", async ([AsParameters] PageRequest pageRequest, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(new GetTenantBookingsQuery(pageRequest), cancellationToken);
            return result.ToResult();
        }).RequireAuthorization();

        builder.MapGet(apiPath + "/get-by-mobileuser", async ([AsParameters] PageRequest pageRequest, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(new GetByMobileUserIdAsyncQuery(pageRequest), cancellationToken);
            return result.ToResult();
        }).RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes(["MobileUser"]).RequireAuthenticatedUser());

        return builder;
    }
}
