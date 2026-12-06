using Adoroid.CarService.Application.Common.Dtos.Auth;
using Adoroid.CarService.Application.Features.Users.Abtracts.Repositories;
using Adoroid.CarService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Repositories.Tenancy;

namespace Adoroid.CarService.Persistence.Repositories;

public class UserRepository(CarServiceDbContext dbContext, ICurrentUserProvider<Guid> currentUserProvider,
    ICurrentTenantProvider<Guid> currentTenantProvider) :
    TenantRepositoryBase<User, Guid, CarServiceDbContext, Guid>
        (dbContext, currentUserProvider, currentTenantProvider, dbContext.UsesSaveChangesAudit), IUserRepository
{
    
    public async Task<AccesTokenDto> AccessTokenByRefreshToken(string refreshToken, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<User?> Create(string name, string surname, string email, string password, string phoneNumber, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public async Task<User?> GetUserByRefreshToken(string refreshToken, CancellationToken cancellationToken = default)
    {
        var user = await Query()
            .FirstOrDefaultAsync(i => i.RefreshToken == refreshToken, cancellationToken);
        return user;
    }

    public async Task<UserToCompany?> GetUserToCompany(Guid userId, CancellationToken cancellationToken = default)
    {
        return await Context.UserToCompanies
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.UserId == userId, cancellationToken);
    }

    public async Task<User?> GetUserWithEmailAndPassword(string email, string password, CancellationToken cancellationToken = default)
    {
        return await Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Email == email && i.Password == password && i.IsActive == true, cancellationToken);
    }

    public async Task<bool> AnyUserWithEmailAndPhonenumber(string email, string phoneNumber, CancellationToken cancellationToken = default)
    {
        return await Query().AsNoTracking()
            .AnyAsync(i => i.Email == email || i.PhoneNumber == phoneNumber, cancellationToken);
    }

    public async Task<User?> GetUserById(Guid userId, CancellationToken cancellationToken = default)
    {
        return await Query()
           .FirstOrDefaultAsync(i => i.Id == userId, cancellationToken);
    }

    public async Task<User?> GetUserByOtpCodeAsync(string otpCode, CancellationToken cancellationToken = default)
    {
        return await Query()
            .FirstOrDefaultAsync(i => i.OtpCode == otpCode, cancellationToken);
    }

    public async Task<User?> GetUserWithEmailAddress(string email, CancellationToken cancellationToken = default)
    {
        return await Query()
            .FirstOrDefaultAsync(i => i.Email == email, cancellationToken);
    }
}
