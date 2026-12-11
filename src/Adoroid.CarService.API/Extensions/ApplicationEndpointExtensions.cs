using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Exceptions.Types;
using Poseidon.Core.Application.Extensions;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.API.Extensions;

internal static class ApplicationEndpointExtensions
{
    internal static async Task<IResult> SendForDataAsync<T>(this IMediator mediator, IRequest<Response<T>> request,
        CancellationToken cancellationToken, bool noContent = false)
    {
        try
        {
            var result = await mediator.Send(request, cancellationToken);
            if (!result.Succeeded)
                return result.ToResult();

            return noContent ? Results.NoContent() : Results.Ok(result.Data);
        }
        catch (ValidationException exception)
        {
            var errors = exception.Errors.GroupBy(error => error.Property ?? string.Empty)
                .ToDictionary(group => group.Key, group => group.SelectMany(error => error.Errors).ToArray());
            return Results.ValidationProblem(errors);
        }
    }
}
