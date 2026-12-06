using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Poseidon.Core.Application.Exceptions.ExceptionDetails;

public class InternalServerExceptionDetail : ProblemDetails
{
    public InternalServerExceptionDetail(string detail)
    {
        Title = ExceptionConsts.BusinessExceptionTitleInternal;
        Detail = detail;
        Status = StatusCodes.Status500InternalServerError;
        Type = ExceptionConsts.BusinessExceptionTypeInternal;
    }
}