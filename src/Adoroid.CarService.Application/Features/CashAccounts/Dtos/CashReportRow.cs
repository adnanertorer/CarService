using Adoroid.CarService.Domain.Enums;

namespace Adoroid.CarService.Application.Features.CashAccounts.Dtos;

public sealed record CashReportRow(Guid CashAccountId, string AccountName, CashAccountType Type, decimal OpeningBalance,
    decimal OpeningEntry, decimal Deposits, decimal ClosingBalance, int EntryCount, decimal Expenses, decimal ServiceIncome,
    decimal SupplierRefunds);
