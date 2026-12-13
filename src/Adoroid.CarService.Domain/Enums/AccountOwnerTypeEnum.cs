using System.ComponentModel;

namespace Adoroid.CarService.Domain.Enums;

public enum AccountOwnerTypeEnum
{
    [Description("Customer")]
    Customer = 1,
    [Description("Mobile User")]
    MobileUser = 2,
    [Description("Supplier")]
    Supplier = 3
}
