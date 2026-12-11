namespace Adoroid.CarService.Application.Features.CashAccounts.Dtos;

public sealed record ExistingServicePaymentDto(Guid Id, decimal Amount, DateTime Date, string? Description);
