namespace Poseidon.Core.Contracts.Auth;

public interface ICurrentUserProvider<TId>
{
    TId? UserId { get; }
    string? Role { get; }
    public string? Name { get; }
    public string? Surname { get; }
    public string? Email { get; }
}
