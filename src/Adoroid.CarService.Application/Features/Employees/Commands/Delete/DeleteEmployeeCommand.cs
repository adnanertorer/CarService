using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Features.Employees.ExecptionMessages;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.Employees.Commands.Delete;

public record DeleteEmployeeCommand(Guid Id) : IRequest<Response<Guid>>;

public class DeleteEmployeeCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser) : IRequestHandler<DeleteEmployeeCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(DeleteEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await unitOfWork.Employees.GetByIdAsync(request.Id, false, cancellationToken);

        if (employee is null)
            return Response<Guid>.Fail(BusinessExceptionMessages.NotFound);

        employee.SoftDelete(Guid.Parse(currentUser.Id!));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Response<Guid>.Success(employee.Id);
    }
}
