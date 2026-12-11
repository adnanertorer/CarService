using Adoroid.CarService.Application.Features.Stock.Abstracts;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands;

internal static class StockItemWrite
{
    public static async Task<Response<Guid>> SaveAsync(IStockRepository stock, Guid? id, StockItemInput input, CancellationToken ct)
    {
        var result = await stock.SaveItemAsync(id, input with
        {
            Name = input.Name!.Trim(),
            Code = string.IsNullOrWhiteSpace(input.Code) ? null : input.Code.Trim(),
            Brand = string.IsNullOrWhiteSpace(input.Brand) ? null : input.Brand.Trim()
        }, ct);
        return result switch
        {
            StockSaveResult.Saved => Response<Guid>.Success(id.GetValueOrDefault()),
            StockSaveResult.MissingItem => Response<Guid>.Fail(BusinessExceptionMessages.ItemNotFound, statusCode: 404),
            StockSaveResult.MissingCategory => Response<Guid>.Fail(BusinessExceptionMessages.CategoryNotFound),
            StockSaveResult.MissingSupplier => Response<Guid>.Fail(BusinessExceptionMessages.SupplierNotFound),
            StockSaveResult.PackageStock => Response<Guid>.Fail(BusinessExceptionMessages.QuantityManagedByPurchases),
            StockSaveResult.UnitInUse => Response<Guid>.Fail(BusinessExceptionMessages.UnitInUse),
            _ => Response<Guid>.Fail(BusinessExceptionMessages.ItemChanged, statusCode: 409)
        };
    }
}
