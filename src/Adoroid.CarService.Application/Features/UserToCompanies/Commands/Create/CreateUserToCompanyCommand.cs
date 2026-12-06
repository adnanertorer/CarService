using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.UserToCompanies.Dtos;
using Adoroid.CarService.Application.Features.UserToCompanies.ExceptionMessages;
using Adoroid.CarService.Application.Features.UserToCompanies.MappingExtensions;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.UserToCompanies.Commands.Create;

public record CreateUserToCompanyCommand(int CompanyUserType)
    : IRequest<Response<UserToCompanyDto>>;

public class CreateUserToCompanyCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : IRequestHandler<CreateUserToCompanyCommand, Response<UserToCompanyDto>>
{
    public async Task<Response<UserToCompanyDto>> Handle(CreateUserToCompanyCommand request, CancellationToken cancellationToken)
    {
        var isExist = await unitOfWork.UserToCompanies.IsExists(Guid.Parse(currentUser.Id!), cancellationToken);

        if (isExist)
            return Response<UserToCompanyDto>.Fail(BusinessExceptionMessages.AlreadyExists);

        var entity = new UserToCompany
        {
            UserId = Guid.Parse(currentUser.Id!),
            UserType = request.CompanyUserType
        };

        await unitOfWork.UserToCompanies.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Response<UserToCompanyDto>.Success(entity.FromEntity());
    }
}

