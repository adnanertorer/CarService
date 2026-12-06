using FluentValidation;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Exceptions.ExceptionDetails;

namespace Poseidon.Core.Application.Pipelines.Validations;

public class RequestValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators) :
    IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators = validators;
    public async Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken, Func<Task<TResponse>> next)
    {
        ValidationContext<object> validationContext = new(request);

        IEnumerable<ValidationExceptionModel> errors = _validators
           .Select(v => v.Validate(validationContext))
           .SelectMany(result => result.Errors)
           .Where(failure => failure != null)
           .GroupBy(
           keySelector: p => p.PropertyName, resultSelector: (propertyName, errors) =>
           new ValidationExceptionModel { Errors = errors.Select(i => i.ErrorMessage), Property = propertyName })
           .ToList();

        if (errors.Any())
            throw new Poseidon.Core.Application.Exceptions.Types.ValidationException(errors);

        TResponse response = await next();
        return response;
    }
}
