using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Application.Features.AccountTransactions.Dtos;
using Adoroid.CarService.Application.Features.AccountTransactions.ExceptionMessages;
using Poseidon.Core.Application.Wrappers;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.AccountTransactions.Queries.GetById;

public record GetByIdAccountTransactionRequest(Guid Id) : IRequest<Response<AccountTransactionDto>>;

public class GetByIdAccountTransactionRequestHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetByIdAccountTransactionRequest, Response<AccountTransactionDto>>
{

    public async Task<Response<AccountTransactionDto>> Handle(GetByIdAccountTransactionRequest request, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.AccountTransactions.GetByIdAsync(request.Id, true, cancellationToken);

        if (result is null)
            return Response<AccountTransactionDto>.Fail(BusinessExceptionMessages.NotFound);

        string ownerName = string.Empty;
        if(result.AccountOwnerType == (int)AccountOwnerTypeEnum.Customer)
        {
            ownerName = await unitOfWork.Customers.GetNameByIdAsync(result.AccountOwnerId, cancellationToken);
        }
        else if (result.AccountOwnerType == (int)AccountOwnerTypeEnum.Supplier)
        {
            ownerName = (await unitOfWork.Suppliers.GetByIdAsync(result.AccountOwnerId.ToString(), true, cancellationToken))?.Name ?? "";
        }
        else
        {
            ownerName = await unitOfWork.MobileUsers.GetNameById(result.AccountOwnerId, cancellationToken);
        }

        var dto = new AccountTransactionDto
        {
            OwnerName = ownerName,
            Id = result.Id,
            TenantId = result.TenantId,
            AccountOwnerId = result.AccountOwnerId,
            AccountOwnerType = result.AccountOwnerType,
            Debt = result.Debt,
            Claim = result.Claim,
            Balance = result.Balance,
            TransactionDate = result.TransactionDate,
            Description = result.Description,
            TransactionType = result.TransactionType,
            ReferenceNumber = result.ReferenceNumber
        };

        return Response<AccountTransactionDto>.Success(dto);
    }
}

