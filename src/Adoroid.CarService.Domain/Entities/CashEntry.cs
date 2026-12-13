using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class CashEntry : TenantEntity<Guid, Guid>
{
    public Guid CashAccountId { get; set; }
    public CashAccount CashAccount { get; set; } = null!;
    public Guid RequestId { get; set; }
    public decimal Amount { get; set; }
    public CashEntryKind Kind { get; set; }
    public Guid? StockPurchaseId { get; set; }
    public StockPurchase? StockPurchase { get; set; }
    public Guid? StockReturnId { get; set; }
    public StockReturn? StockReturn { get; set; }
    public Guid? MainServiceId { get; set; }
    public MainService? MainService { get; set; }
    public Guid? AccountingTransactionId { get; set; }
    public AccountingTransaction? AccountingTransaction { get; set; }
    public string Description { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
}
