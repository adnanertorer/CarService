using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Poseidon.Core.Application.Exceptions.ExceptionDetails;

public class BusinessExceptionDetail : ProblemDetails
{
    public BusinessExceptionDetail(string detail)
    {
        Title = ExceptionConsts.BusinessExceptionTitleRule;
        Detail = detail;
        Status = StatusCodes.Status400BadRequest;
        Type = ExceptionConsts.BusinessExceptionTypeValidation;
    }
}