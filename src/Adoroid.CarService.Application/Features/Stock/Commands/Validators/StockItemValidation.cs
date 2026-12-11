using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using FluentValidation;

namespace Adoroid.CarService.Application.Features.Stock.Commands.Validators;

internal sealed class StockItemValidation : AbstractValidator<StockItemInput>
{
    private static readonly string[] Units = ["adet", "takım", "litre", "kg", "metre"];

    public StockItemValidation(bool requireVersion)
    {
        RuleFor(input => input).Must(input => !string.IsNullOrWhiteSpace(input.Name) && input.Name.Trim().Length <= 150 &&
                (input.Code?.Trim().Length ?? 0) <= 60 && (input.Brand?.Trim().Length ?? 0) <= 80)
            .WithMessage(BusinessExceptionMessages.InvalidItemDetails);
        RuleFor(input => input).Must(input => input.CategoryId != Guid.Empty && Units.Contains(input.Unit) &&
                (!requireVersion || input.Version.HasValue))
            .WithMessage(BusinessExceptionMessages.InvalidItemSelection);
        RuleFor(input => input).Must(input => (input.PurchaseUnitPrice is null || IsValidPrice(input.PurchaseUnitPrice)) &&
                (!input.IsSellable || IsValidPrice(input.SaleUnitPrice)))
            .WithMessage(BusinessExceptionMessages.InvalidUnitPrice);
    }

    internal static bool IsValidPrice(decimal? value) =>
        value is decimal price && price >= 0 && price <= 9_999_999_999_999_999.99m && decimal.Round(price, 2) == price;
}
