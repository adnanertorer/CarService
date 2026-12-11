using Adoroid.CarService.Application.Features.CashAccounts.Abstracts;
using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts.Commands.DepositToCash;

public sealed class DepositToCashAccountCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<DepositToCashAccountCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(DepositToCashAccountCommand request, CancellationToken ct)
    {
        return await unitOfWork.CashAccounts.DepositAsync(request.CashAccountId, request.RequestId, request.Amount,
            request.Description!.Trim(), ct) switch
        {
            CashDepositResult.Saved => Response<Guid>.Success(request.CashAccountId),
            CashDepositResult.MissingAccount => Response<Guid>.Fail(BusinessExceptionMessages.CashAccountNotFound, statusCode: 404),
            _ => Response<Guid>.Fail(BusinessExceptionMessages.ThisTransactionHasAlreadyBeenRecordedWithDifferentInformation, statusCode: 409)
        };
    }
}
