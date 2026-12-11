using Adoroid.CarService.API.Extensions;
using Adoroid.CarService.Application.Features.Vehicles.Commands.Create;
using Adoroid.CarService.API.VehicleCatalog;
using Adoroid.CarService.Application.Features.Vehicles.Commands.Delete;
using Adoroid.CarService.Application.Features.Vehicles.Commands.Update;
using Adoroid.CarService.Application.Features.Vehicles.Dtos;
using Adoroid.CarService.Application.Features.Vehicles.Queries.GetById;
using Adoroid.CarService.Application.Features.Vehicles.Queries.GetBySerialNumber;
using Adoroid.CarService.Application.Features.Vehicles.Queries.GetList;
using Poseidon.Core.Application.Requests;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Extensions;

namespace Adoroid.CarService.API.Endpoints;

public static class VehicleEndpointsMap
{
    private const string apiPath = "/api/vehicle";
    private const string mobileUserScheme = "MobileUser";

    public static IEndpointRouteBuilder VehicleEndpoint(this IEndpointRouteBuilder builder)
    {
        var schemes = new[] { JwtBearerDefaults.AuthenticationScheme, mobileUserScheme };

        var catalog = builder.MapGroup(apiPath + "/catalog")
            .RequireAuthorization(policy => policy.AddAuthenticationSchemes(schemes).RequireAuthenticatedUser());
        catalog.MapGet("/brands", async (int? year, VeriApiVehicleCatalog source, CancellationToken cancellationToken) =>
            IsCatalogYear(year) ? CatalogResult(await source.GetBrandsAsync(year, cancellationToken)) : InvalidCatalogInput());
        catalog.MapGet("/models", async (string brand, int? year, VeriApiVehicleCatalog source, CancellationToken cancellationToken) =>
            IsCatalogYear(year) && ValidCatalogName(brand)
                ? CatalogResult(await source.GetModelsAsync(brand.Trim(), year, cancellationToken)) : InvalidCatalogInput());
        catalog.MapGet("/types", async (string brand, string model, int year, VeriApiVehicleCatalog source, CancellationToken cancellationToken) =>
            IsCatalogYear(year) && ValidCatalogName(brand) && ValidCatalogName(model)
                ? CatalogResult(await source.GetTypesAsync(brand.Trim(), model.Trim(), year, cancellationToken)) : InvalidCatalogInput());

        builder.MapPoseidonCommand<CreateVehicleCommand, VehicleDto>(apiPath)
            .RequireAuthorization(policy =>
                policy.AddAuthenticationSchemes(schemes).RequireAuthenticatedUser()
            );

        builder.MapPoseidonCommand<AssignVehicleToUserCommand, VehicleDto>(apiPath + "/assing-vehicle", "POST")
            .RequireAuthorization(policy =>
                policy.AddAuthenticationSchemes([mobileUserScheme]).RequireAuthenticatedUser()
            );

        builder.MapPoseidonCommand<UpdateVehicleCommand, VehicleDto>(apiPath, "PUT").RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes(schemes).RequireAuthenticatedUser());

        builder.MapDelete(apiPath + "/{id}", async (string id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(id, out var guid))
                return Results.BadRequest("Invalid vehicle id.");

            var result = await mediator.Send(new DeleteVehicleCommand(guid), cancellationToken);
            return result.ToResult();
        }).RequireAuthorization();

        builder.MapGet(apiPath + "/{id}", async (string id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(id, out var guid))
                return Results.BadRequest("Invalid vehicle id.");

            var result = await mediator.Send(new GetByIdVehicleRequest(guid), cancellationToken);
            return result.ToResult();
        }).RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes(schemes).RequireAuthenticatedUser());

        builder.MapGet(apiPath + "/list", async ([AsParameters] PageRequest pageRequest, string customerId, string? search, IMediator mediator, CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(customerId, out var guid))
                return Results.BadRequest("Invalid customer id.");

            var result = await mediator.Send(new GetListVehiclesQuery(pageRequest, guid, search), cancellationToken);
            return result.ToResult();
        }).RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes([JwtBearerDefaults.AuthenticationScheme]).RequireAuthenticatedUser());

        builder.MapGet(apiPath + "/my-vehicles", async ([AsParameters] PageRequest pageRequest, string? search, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(new GetMyVehicleListQuery(pageRequest, search), cancellationToken);
            return result.ToResult();
        }).RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes([mobileUserScheme]).RequireAuthenticatedUser());

        builder.MapGet(apiPath + "/getby-serialnumber", async (string plateNumber, string serialNumber, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(new GetBySerialNumberQuery(plateNumber, serialNumber), cancellationToken);
            return result.ToResult();
        }).RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes(schemes).RequireAuthenticatedUser());

        return builder;
    }

    private static bool IsCatalogYear(int? year) => year is null || year >= 1900 && year <= DateTime.UtcNow.Year + 1;
    private static bool ValidCatalogName(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 250;
    private static IResult InvalidCatalogInput() => Results.BadRequest("Araç kataloğu parametreleri geçersiz.");

    private static IResult CatalogResult<T>(T[]? options) =>
        options is null
            ? Results.Problem("Araç kataloğuna şu anda erişilemiyor.", statusCode: StatusCodes.Status503ServiceUnavailable)
            : Results.Ok(options);
}
