using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands.UpdateStockCategory;

public sealed record UpdateStockCategoryCommand(Guid Id, StockCategoryInput Input) : IRequest<Response<Guid>>;

public sealed class UpdateStockCategoryCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<UpdateStockCategoryCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(UpdateStockCategoryCommand request, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.Stock.SaveCategoryAsync(request.Id, request.Input.Name!.Trim(), cancellationToken);
        return result switch
        {
            StockCategorySaveResult.Missing => Response<Guid>.Fail(BusinessExceptionMessages.CategoryNotFound, statusCode: 404),
            StockCategorySaveResult.Duplicate => Response<Guid>.Fail(BusinessExceptionMessages.DuplicateCategory, statusCode: 409),
            _ => Response<Guid>.Success(request.Id)
        };
    }
}
