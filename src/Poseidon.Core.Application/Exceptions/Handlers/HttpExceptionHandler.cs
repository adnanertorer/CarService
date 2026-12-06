using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Poseidon.Core.Application.Exceptions.ExceptionDetails;
using Poseidon.Core.Application.Exceptions.Extensions;
using Poseidon.Core.Application.Exceptions.Types;

namespace Poseidon.Core.Application.Exceptions.Handlers;

public class HttpExceptionHandler : ExceptionHandler
{
    private readonly ILogger _logger;
    private HttpResponse? _response;

    public HttpExceptionHandler() : this(NullLogger.Instance)
    {
    }

    internal HttpExceptionHandler(ILogger logger) => _logger = logger;

    public HttpResponse Response
    {
        get => _response ?? throw new ArgumentNullException(nameof(_response));
        set => _response = value;
    }

    protected override Task HandleException(BusinessException businessException)
    {
        Response.StatusCode = StatusCodes.Status400BadRequest;
        string detail = new BusinessExceptionDetail(businessException.Message).AsJson();
        return Response.WriteAsync(detail);
    }

    protected override Task HandleException(ValidationException validationException)
    {
        Response.StatusCode = StatusCodes.Status400BadRequest;
        string details = new ValidationExceptionDetail(validationException.Errors).AsJson();
        return Response.WriteAsync(details);
    }

    protected override Task HandleException(Exception exception)
    {
        _logger.LogError(exception, "An unhandled exception occurred while processing the request.");
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        string details = new InternalServerExceptionDetail("An unexpected error occurred.").AsJson();
        return Response.WriteAsync(details);
    }

    protected override Task HandleCustomException(CustomException customException)
    {
        Response.StatusCode = (int)customException.StatusCode;
        string details = new CustomExceptionDetail((int)customException.StatusCode, customException.Title, customException.Message).AsJson();
        return Response.WriteAsync(details);
    }
}
