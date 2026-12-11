using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts.Commands.DepositToCash;

public sealed record DepositToCashAccountCommand(Guid CashAccountId, Guid RequestId, decimal Amount, string? Description)
    : IRequest<Response<Guid>>;
