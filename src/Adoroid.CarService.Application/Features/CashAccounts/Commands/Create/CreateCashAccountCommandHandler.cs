using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts.Commands.Create;

public sealed class CreateCashAccountCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCashAccountCommand, Response<CashAccountDto>>
{
    public async Task<Response<CashAccountDto>> Handle(CreateCashAccountCommand request, CancellationToken ct)
    {
        var account = await unitOfWork.CashAccounts.CreateAccountAsync(request.Name!.Trim(), request.Type, ct);
        return account is null
            ? Response<CashAccountDto>.Fail(BusinessExceptionMessages.AccountAlreadyExists, statusCode: 409)
            : Response<CashAccountDto>.Success(account);
    }
}
