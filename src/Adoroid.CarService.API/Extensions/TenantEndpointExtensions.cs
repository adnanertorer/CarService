using Adoroid.CarService.Application;
using Adoroid.CarService.Application.Common.Abstractions;

namespace Adoroid.CarService.API.Extensions;

internal static class TenantEndpointExtensions
{
    public static RouteHandlerBuilder WithTenantHeader(this RouteHandlerBuilder builder)
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            var httpContext = context.HttpContext;
            if (!httpContext.Request.Headers.TryGetValue("X-Tenant-Id", out var header)
                || header.Count != 1 || !Guid.TryParse(header[0], out var tenantId) || tenantId == Guid.Empty)
            {
                return Results.BadRequest("X-Tenant-Id must contain a tenant ID.");
            }

            var currentUser = httpContext.RequestServices.GetRequiredService<CurrentUser>();
            if (!currentUser.TrySetRequestTenant(tenantId))
                return Results.Forbid();

            var unitOfWork = httpContext.RequestServices.GetRequiredService<IUnitOfWork>();
            if (!await unitOfWork.Companies.IsCompanyExistsAsync(tenantId, httpContext.RequestAborted))
                return Results.Unauthorized();

            return await next(context);
        });
    }

    public static RouteHandlerBuilder WithNewTenant(this RouteHandlerBuilder builder)
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            var currentUser = context.HttpContext.RequestServices.GetRequiredService<CurrentUser>();
            if (!currentUser.TrySetRequestTenant(Guid.NewGuid()))
                return Results.Forbid();

            return await next(context);
        });
    }
}
