using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.UserToCompanies.Dtos;
using Adoroid.CarService.Application.Features.UserToCompanies.ExceptionMessages;
using Adoroid.CarService.Application.Features.UserToCompanies.MappingExtensions;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.UserToCompanies.Commands.Update;

public record UpdateUserToCompanyCommand(Guid Id, int CompanyUserType) : IRequest<Response<UserToCompanyDto>>;

public class UpdateUserToCompanyCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : IRequestHandler<UpdateUserToCompanyCommand, Response<UserToCompanyDto>>
{
    public async Task<Response<UserToCompanyDto>> Handle(UpdateUserToCompanyCommand request, CancellationToken cancellationToken)
    {
        var entity = await unitOfWork.UserToCompanies.GetByIdAsync(request.Id, false, cancellationToken);

        if (entity is null)
            return Response<UserToCompanyDto>.Fail(BusinessExceptionMessages.NotFound);

        
        entity.UserType = request.CompanyUserType;
        entity.UserId = Guid.Parse(currentUser.Id!);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Response<UserToCompanyDto>.Success(entity.FromEntity());
    }
}

