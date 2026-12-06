using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Poseidon.Core.Application.Exceptions.ExceptionDetails;

public class ValidationExceptionDetail : ProblemDetails
{
    public IEnumerable<ValidationExceptionModel> Errors { get; set; }

    public ValidationExceptionDetail(IEnumerable<ValidationExceptionModel> errors)
    {
        Title = ExceptionConsts.BusinessExceptionTitleValidation;
        Detail = "One or more validation errors occurred.";
        Errors = errors;
        Status = StatusCodes.Status400BadRequest;
        Type = ExceptionConsts.BusinessExceptionTypeValidation;
    }
}