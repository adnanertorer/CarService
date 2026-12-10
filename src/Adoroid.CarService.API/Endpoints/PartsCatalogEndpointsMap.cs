using Adoroid.CarService.API.VehicleCatalog;
using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Domain.Entities;

namespace Adoroid.CarService.API.Endpoints;

internal static class PartsCatalogEndpointsMap
{
    public static void MapPartsCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/mainservice/{mainServiceId:guid}/parts-catalog")
            .RequireAuthorization();

        group.MapGet("/models", (Guid mainServiceId, IUnitOfWork unitOfWork, EmshCloudPartsCatalog catalog, CancellationToken ct) =>
            WithVehicleAsync(mainServiceId, unitOfWork,
                async vehicle => Results.Ok(await catalog.GetModelsAsync(vehicle, ct)), ct));

        group.MapGet("/variants", (Guid mainServiceId, int modelId, IUnitOfWork unitOfWork, EmshCloudPartsCatalog catalog, CancellationToken ct) =>
            WithVehicleAsync(mainServiceId, unitOfWork,
                async vehicle => Results.Ok(await catalog.GetVariantsAsync(vehicle, modelId, ct)), ct));

        group.MapGet("/parts", (Guid mainServiceId, int modelId, int carId, string? q, bool? oe, int? page,
            IUnitOfWork unitOfWork, EmshCloudPartsCatalog catalog, CancellationToken ct) =>
        {
            var pageNumber = page ?? 1;
            if (pageNumber < 1 || q?.Length > 80)
                return Task.FromResult(Results.BadRequest("Geçersiz parça arama parametresi."));

            return WithVehicleAsync(mainServiceId, unitOfWork, async vehicle =>
            {
                var result = await catalog.GetPartsAsync(vehicle, modelId, carId, q?.Trim(), oe == true, pageNumber, ct);
                return result is null ? Results.BadRequest("Bu araç varyantı doğrulanamadı.") : Results.Ok(result);
            }, ct);
        });
    }

    private static async Task<IResult> WithVehicleAsync(Guid mainServiceId, IUnitOfWork unitOfWork,
        Func<Vehicle, Task<IResult>> action, CancellationToken cancellationToken)
    {
        var service = await unitOfWork.MainServices.GetByIdAsync(mainServiceId, cancellationToken: cancellationToken);
        if (service?.Vehicle is not { } vehicle)
            return Results.NotFound();

        try
        {
            return await action(vehicle);
        }
        catch (PartsCatalogUnavailableException)
        {
            return Results.Problem("Parça kataloğuna şu anda erişilemiyor.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
