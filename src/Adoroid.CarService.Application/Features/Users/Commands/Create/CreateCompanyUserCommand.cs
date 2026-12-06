using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Records;
using Adoroid.CarService.Application.Features.Users.Dtos;
using Adoroid.CarService.Application.Features.Users.ExceptionMessages;
using Adoroid.CarService.Application.Features.Users.Templates;
using Adoroid.CarService.Domain.Entities;
using MassTransit;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;
using UserDto = Adoroid.CarService.Application.Features.Users.Dtos.UserDto;
namespace Adoroid.CarService.Application.Features.Users.Commands.Create;

public record CreateCompanyUserCommand(CreateUserDto CreateUserDto, CreateCompanyDto CreateCompanyDto) : IRequest<Poseidon.Core.Application.Wrappers.Response<UserDto>>;

public class CreateCompanyUserCommandHandler(IUnitOfWork unitOfWork, IAesEncryptionHelper aesEncryptionHelper,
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

        var encryptedPassword = aesEncryptionHelper.Encrypt(request.CreateUserDto.Password);
        string otpCode = new Random().Next(100000, 999999).ToString();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.CreateUserDto.Name,
            Surname = request.CreateUserDto.Surname,
            Email = request.CreateUserDto.Email,
            Password = encryptedPassword,
            PhoneNumber = request.CreateUserDto.PhoneNumber,
            OtpCode = otpCode,
            IsActive = true
        };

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

       /* var mailBody = MailTemplates.GetVerificationEmailTemplate;
        mailBody = mailBody.Replace("{{OTP_CODE}}", otpCode)
            .Replace("{{ACTION_URL}}", "https://app.fixybear.com/opt-approve")
            .Replace("{{SUPPORT_EMAIL}}", "info@fixybear.com")
            .Replace("{{CURRENT_YEAR}}", DateTime.UtcNow.Year.ToString())
            .Replace("{{PRIVACY_URL}}", "https://fixybear.com/privacy");

        var emailText = new SendMailRequest(new Common.Dtos.MailModel
        {
            Body = mailBody,
            IsBodyHtml = true,
            Recipient = request.CreateUserDto.Email,
            SenderDisplayName = "FixyBear",
            Subject = "FixyBear Kayıt"
        }); 

        await publishEndpoint.Publish(emailText, cancellationToken); */

        return Poseidon.Core.Application.Wrappers.Response<UserDto>.Success(new UserDto
        {
            Id = user.Id,
            TenantId = user.TenantId,
            Name = user.Name,
            Surname = user.Surname,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber
        });
    }
}
