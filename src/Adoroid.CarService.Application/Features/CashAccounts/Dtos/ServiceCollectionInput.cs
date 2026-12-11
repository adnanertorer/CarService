namespace Adoroid.CarService.Application.Features.CashAccounts.Dtos;

public sealed record ServiceCollectionInput(Guid CashAccountId, Guid RequestId, decimal Amount, string? Description);
