namespace Adoroid.CarService.Application.Features.CashAccounts.Dtos;

public sealed record ServiceCollectionDto(decimal Due, decimal Collected, bool CanCollect,
    IReadOnlyList<ExistingServicePaymentDto> ExistingPayments);
