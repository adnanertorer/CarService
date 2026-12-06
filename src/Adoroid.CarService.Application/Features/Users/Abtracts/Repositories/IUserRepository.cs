using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Contracts.Tenancy;

namespace Adoroid.CarService.Application.Features.Users.Abtracts.Repositories;

public interface IUserRepository : ITenantRepository<User, Guid, Guid>,
    IAsyncTenantRepository<User, Guid, Guid>
{
    Task<User?> Create(string name, string surname, string email, string password, string phoneNumber, CancellationToken cancellationToken = default);
    Task<User?> GetUserWithEmailAndPassword(string email, string password, CancellationToken cancellationToken = default);

    Task<bool> AnyUserWithEmailAndPhonenumber(string email, string phoneNumber, CancellationToken cancellationToken = default);
    Task<AccesTokenDto> AccessTokenByRefreshToken(string refreshToken, CancellationToken cancellationToken = default);
    Task<User?> GetUserByRefreshToken(string refreshToken, CancellationToken cancellationToken = default);
    Task<UserToCompany?> GetUserToCompany(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetUserById(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetUserByOtpCodeAsync(string otpCode, CancellationToken cancellationToken = default);
    Task<User?> GetUserWithEmailAddress(string email, CancellationToken cancellationToken = default);
}
