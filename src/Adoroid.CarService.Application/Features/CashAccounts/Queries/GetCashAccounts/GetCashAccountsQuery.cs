using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts.Queries.GetCashAccounts;

public sealed record GetCashAccountsQuery() : IRequest<Response<List<CashAccountDto>>>;

public sealed class GetCashAccountsQueryHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetCashAccountsQuery, Response<List<CashAccountDto>>>
{
    public async Task<Response<List<CashAccountDto>>> Handle(GetCashAccountsQuery request, CancellationToken cancellationToken)
    {
        return Response<List<CashAccountDto>>.Success(await unitOfWork.CashAccounts.ListAccountsAsync(cancellationToken));
    }
}
