using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts.Commands.CollectServicePayment;

public sealed record CollectServicePaymentCommand(Guid ServiceId, ServiceCollectionInput Input) : IRequest<Response<Guid>>;

public sealed class CollectServicePaymentCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<CollectServicePaymentCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(CollectServicePaymentCommand request, CancellationToken cancellationToken)
    {
        var note = request.Input.Description?.Trim();
        var input = request.Input with
        {
            Description = string.IsNullOrEmpty(note) ? "Servis tahsilatı" : note
        };
        var error = await unitOfWork.CashAccounts.CollectAsync(request.ServiceId, input, cancellationToken);
        return error is null ? Response<Guid>.Success(request.ServiceId) : Response<Guid>.Fail(error);
    }
}
