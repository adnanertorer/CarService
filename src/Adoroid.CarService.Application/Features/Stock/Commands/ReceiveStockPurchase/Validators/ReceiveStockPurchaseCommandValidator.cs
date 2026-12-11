using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;
using Adoroid.CarService.Application.Features.Stock.Commands.Validators;
using Adoroid.CarService.Application.Common.Reporting;
namespace Adoroid.CarService.Application.Features.Stock.Commands.ReceiveStockPurchase.Validators;

public sealed class ReceiveStockPurchaseCommandValidator : AbstractValidator<ReceiveStockPurchaseCommand>
{
    public ReceiveStockPurchaseCommandValidator()
    {
        RuleFor(request => request.Input).Must(input => input.RequestId != Guid.Empty &&
                input.SupplierId != Guid.Empty && input.PackageCount is >= 1 and <= 1_000_000 &&
                input.PackageLitres is > 0 and <= 999_999_999_999.999m &&
                decimal.Round(input.PackageLitres, 3) == input.PackageLitres &&
                StockItemValidation.IsValidPrice(input.PackagePrice) && (input.Description?.Trim().Length ?? 0) <= 250)
            .WithMessage(BusinessExceptionMessages.InvalidPurchaseDetails);
        RuleFor(request => request.Input).Must(input =>
                (!input.InvoiceDate.HasValue || ReportingPeriod.IsValidPastDate(input.InvoiceDate.Value)) &&
                (input.SupplierInvoiceNumber?.Trim().Length ?? 0) <= 100)
            .WithMessage(BusinessExceptionMessages.InvalidInvoice);
    }
}
