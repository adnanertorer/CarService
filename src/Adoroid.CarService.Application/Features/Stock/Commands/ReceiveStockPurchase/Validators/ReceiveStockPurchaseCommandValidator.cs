using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;
using Adoroid.CarService.Application.Features.Stock.Commands.Validators;
using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Domain.Entities;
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
        RuleFor(request => request.Input).Must(input => input.BoxesPerCarton is null ||
            (input.BoxesPerCarton.Value > 0 && input.PackageCount % input.BoxesPerCarton.Value == 0))
            .WithMessage(BusinessExceptionMessages.InvalidCarton);
        RuleFor(request => request.Input).Must(input =>
                (!input.SaleUnitPrice.HasValue || StockItemValidation.IsValidPrice(input.SaleUnitPrice)) &&
                (!input.OpeningStockUnitPrice.HasValue || StockItemValidation.IsValidPrice(input.OpeningStockUnitPrice)))
            .WithMessage(BusinessExceptionMessages.InvalidUnitPrice);
        RuleFor(request => request.Input).Must(input =>
                (!input.InvoiceDate.HasValue || ReportingPeriod.IsValidPastDate(input.InvoiceDate.Value)) &&
                (input.SupplierInvoiceNumber?.Trim().Length ?? 0) <= 100)
            .WithMessage(BusinessExceptionMessages.InvalidInvoice);
        RuleFor(request => request.Input)
            .Must(input => input.VatRate.HasValue ? Enum.IsDefined(input.VatRate.Value) : !input.VatIncluded)
            .WithMessage(BusinessExceptionMessages.InvalidVatRate);
        RuleFor(request => request.Input)
            .Must(input => input.VatAmount == StockPurchase.CalculateVatAmount(
                input.EnteredAmount, input.VatRate, input.VatIncluded))
            .WithMessage(BusinessExceptionMessages.InvalidVatAmount)
            .When(request => request.Input.VatAmount.HasValue &&
                (!request.Input.VatRate.HasValue || Enum.IsDefined(request.Input.VatRate.Value)) &&
                StockItemValidation.IsValidPrice(request.Input.PackagePrice) && request.Input.PackageCount is >= 1 and <= 1_000_000);
    }
}
