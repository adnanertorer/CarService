namespace Adoroid.CarService.Application.Features.CashAccounts.Dtos;

public sealed record CashStatement(List<CashReportRow> Accounts, List<CashEntryDto> Entries, bool HasMore);
