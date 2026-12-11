using Adoroid.CarService.Domain.Entities;

namespace Adoroid.CarService.Application.Features.CashAccounts.Dtos;

public sealed record CashEntryDto(Guid Id, Guid CashAccountId, string AccountName, decimal Amount, string Description,
    DateTimeOffset OccurredAt, bool IsOpeningBalance, CashEntryKind Kind);
