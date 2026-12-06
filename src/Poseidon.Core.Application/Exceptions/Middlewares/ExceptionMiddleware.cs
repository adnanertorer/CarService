using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Poseidon.Core.Application.Exceptions.Handlers;

namespace Poseidon.Core.Application.Exceptions.Middlewares;

public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public ExceptionMiddleware(RequestDelegate next)
        : this(next, NullLogger<ExceptionMiddleware>.Instance)
    {
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var response = context.Response;
            response.ContentType = "application/json";
            var exceptionHandler = new HttpExceptionHandler(logger) { Response = response };
            await exceptionHandler.HandleExceptionAsync(exception);
        }
    }
}
