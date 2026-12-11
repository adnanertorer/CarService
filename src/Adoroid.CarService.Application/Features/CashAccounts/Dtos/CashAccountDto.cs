using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Features.CashAccounts.Dtos;

public sealed record CashAccountDto(Guid Id, string Name, CashAccountType Type, decimal Balance,
    decimal? OpeningBalance = null, bool HasMovements = false);
