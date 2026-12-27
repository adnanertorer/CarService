using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Records;
using Adoroid.CarService.Application.Features.Users.Dtos;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Adoroid.CarService.Application.Features.Users.Templates;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using MassTransit;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;
using UserDto = Adoroid.CarService.Application.Features.Users.Dtos.UserDto;
namespace Adoroid.CarService.Application.Features.Users.Commands.Create;

public record CreateCompanyUserCommand(CreateUserDto CreateUserDto, CreateCompanyDto CreateCompanyDto) : IRequest<Poseidon.Core.Application.Wrappers.Response<UserDto>>;

public class CreateCompanyUserCommandHandler(IUnitOfWork unitOfWork, IPasswordHasher passwordHasher, IOtpService otpService,
    ILogger<CreateCompanyUserCommandHandler> logger, IPublishEndpoint publishEndpoint) : IRequestHandler<CreateCompanyUserCommand, Poseidon.Core.Application.Wrappers.Response<UserDto>>
{
    public async Task<Poseidon.Core.Application.Wrappers.Response<UserDto>> Handle(CreateCompanyUserCommand request, CancellationToken cancellationToken)
    {
        var userExist = await unitOfWork.Users.AnyUserWithEmailAndPhonenumber(request.CreateUserDto.Email,
            request.CreateUserDto.PhoneNumber, cancellationToken);

        if (userExist)
            return Poseidon.Core.Application.Wrappers.Response<UserDto>.Fail(BusinessExceptionMessages.UserAlreadyExists);

        var company = new Company
        {
            AuthorizedName = request.CreateCompanyDto.AuthorizedName,
            AuthorizedSurname = request.CreateCompanyDto.AuthorizedSurname,
            CityId = request.CreateCompanyDto.CityId,
            CompanyAddress = request.CreateCompanyDto.CompanyAddress,
            CompanyEmail = request.CreateCompanyDto.CompanyEmail,
            CompanyName = request.CreateCompanyDto.CompanyName,
            CompanyPhone = request.CreateCompanyDto.CompanyPhone,
            DistrictId = request.CreateCompanyDto.DistrictId,
            TaxNumber = request.CreateCompanyDto.TaxNumber,
            TaxOffice = request.CreateCompanyDto.TaxOffice
        };

        var hashedPassword = passwordHasher.Hash(request.CreateUserDto.Password);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.CreateUserDto.Name,
            Surname = request.CreateUserDto.Surname,
            Email = request.CreateUserDto.Email,
            Password = hashedPassword,
            PhoneNumber = request.CreateUserDto.PhoneNumber,
            IsActive = true,
            EmailConfirmed = false
        };
        var otpCode = otpService.Issue(user, OtpPurpose.EmailVerification);

        var entity = new UserToCompany
        {
            UserId = user.Id,
            UserType = (int)CompanyUserTypeEnum.Master
        };

        await unitOfWork.Companies.AddAsync(company, cancellationToken);
        await unitOfWork.Users.AddAsync(user, cancellationToken);
        await unitOfWork.UserToCompanies.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Company and owner created for tenant {TenantId} with user {UserId}.", company.Id, user.Id);

        try
        {
            await publishEndpoint.Publish(VerificationEmail.Create(user.Email, otpCode), cancellationToken);
        }
        catch (Exception ex)
        {
            // The account is already saved; the user can ask for a new code from the resend endpoint.
            logger.LogError(ex, "Doğrulama e-postası kuyruğa eklenemedi. UserId: {UserId}", user.Id);
        }

        return Poseidon.Core.Application.Wrappers.Response<UserDto>.Success(new UserDto
        {
            Id = user.Id,
            TenantId = user.TenantId,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber
        }, BusinessExceptionMessages.RegistrationVerificationSent);
    }
}
