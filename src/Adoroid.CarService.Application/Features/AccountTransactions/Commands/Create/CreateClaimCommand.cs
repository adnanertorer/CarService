using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Application.Features.AccountTransactions.Dtos;
using Adoroid.CarService.Application.Features.AccountTransactions.MapperExtensions;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.AccountTransactions.Commands.Create;
public record CreateClaimCommand(Guid CustomerId, AccountOwnerTypeEnum AccountOwnerType, decimal Claim, DateTime TransactionDate, string? Description) 
    : IRequest<Response<AccountTransactionDto>>;

public class CreateClaimCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<CreateClaimCommand, Response<AccountTransactionDto>>
{
    public async Task<Response<AccountTransactionDto>> Handle(CreateClaimCommand request, CancellationToken cancellationToken)
    {

        var repository = unitOfWork.AccountTransactions;

        var balance = await repository.GetBalanceAsync(request.CustomerId, cancellationToken);

        var entity = new AccountingTransaction
        {
            Claim = request.Claim,
            Debt = 0,
            TransactionDate = request.TransactionDate,
            Balance = balance - request.Claim,
            AccountOwnerId = request.CustomerId,
            AccountOwnerType = (int)request.AccountOwnerType,
            TransactionType = (int)TransactionTypeEnum.Receivable,
            Description = request.Description
        };

        await unitOfWork.AccountTransactions.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Response<AccountTransactionDto>.Success(entity.FromEntity());
    }
}

