using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Features.Stock.Dtos;
using Adoroid.CarService.Application.Features.Stock.ExceptionMessages;
using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.Stock.Commands.CreateStockCategory;

public sealed record CreateStockCategoryCommand(StockCategoryInput Input) : IRequest<Response<Guid>>;

public sealed class CreateStockCategoryCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<CreateStockCategoryCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(CreateStockCategoryCommand request, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.Stock.SaveCategoryAsync(null, request.Input.Name!.Trim(), cancellationToken);
        return result switch
        {
            StockCategorySaveResult.Missing => Response<Guid>.Fail(BusinessExceptionMessages.CategoryNotFound, statusCode: 404),
            StockCategorySaveResult.Duplicate => Response<Guid>.Fail(BusinessExceptionMessages.DuplicateCategory, statusCode: 409),
            _ => Response<Guid>.Success(Guid.Empty)
        };
    }
}
