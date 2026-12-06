namespace Poseidon.Core.Application.Exceptions.ExceptionDetails;

public class ValidationExceptionModel
{
    public string? Property { get; set; }
    public IEnumerable<string> Errors { get; set; } = Enumerable.Empty<string>();
}