using Adoroid.CarService.Application.Features.CashAccounts.Dtos;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts.Commands.Create;

public sealed record CreateCashAccountCommand(string? Name, CashAccountType Type) : IRequest<Response<CashAccountDto>>;
