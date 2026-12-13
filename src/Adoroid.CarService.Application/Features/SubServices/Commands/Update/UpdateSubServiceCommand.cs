using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.SubServices.Dtos;
using Adoroid.CarService.Application.Features.SubServices.ExceptionMessages;
using Adoroid.CarService.Application.Features.SubServices.MapperExtensions;
using Poseidon.Core.Application.Wrappers;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.SubServices.Commands.Update;

public record UpdateSubServiceCommand(Guid Id, string Operation, Guid? EmployeeId, DateTime OperationDate, string? Description,
    string? Material, string? MaterialBrand, decimal? MaterialCost, Guid? SupplierId, decimal? Discount, decimal Cost,
    Guid? StockItemId = null, decimal? StockQuantity = null, bool DeductExistingStock = false,
    string? StockUsageUnit = null) : IRequest<Response<SubServiceDto>>;

public class UpdateSubServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser,
    ILogger<UpdateSubServiceCommandHandler> logger)
    : IRequestHandler<UpdateSubServiceCommand, Response<SubServiceDto>>
{
    
    public async Task<Response<SubServiceDto>> Handle(UpdateSubServiceCommand request, CancellationToken cancellationToken)
    {
        var entity = await unitOfWork.SubServices.GetByIdAsync(request.Id, false, cancellationToken);

        if (entity is null)
            return Response<SubServiceDto>.Fail(BusinessExceptionMessages.NotFound);

        var mainServiceEntity = await unitOfWork.MainServices.GetByIdAsync(entity.MainServiceId, false, cancellationToken);
        if (mainServiceEntity == null)
            return Response<SubServiceDto>.Fail(BusinessExceptionMessages.MainServiceNotFound);

        if (mainServiceEntity.Invoice is not null)
            return Response<SubServiceDto>.Fail(BusinessExceptionMessages.InvoicedServiceCannotChange);

        if (mainServiceEntity.ServiceStatus == (int)MainServiceStatusEnum.Done &&
            (await unitOfWork.CashAccounts.GetCollectionAsync(mainServiceEntity.Id, cancellationToken))?.Collected > 0)
            return Response<SubServiceDto>.Fail(BusinessExceptionMessages.CollectedServiceCannotChange);

        var employeeId = request.EmployeeId == Guid.Empty ? null : request.EmployeeId;
        var employee = employeeId is Guid id
            ? await unitOfWork.Employees.GetByIdAsync(id, true, cancellationToken)
            : null;

        if (employeeId.HasValue && employee == null)
            return Response<SubServiceDto>.Fail(BusinessExceptionMessages.EmployeeNotFound);

        var companyRepresentativeName = employeeId.HasValue ? null : entity.CompanyRepresentativeName;
        if (!employeeId.HasValue && companyRepresentativeName is null)
        {
            var company = await unitOfWork.Companies.GetByIdAsync(mainServiceEntity.TenantId, cancellationToken);
            if (company is null)
                return Response<SubServiceDto>.Fail(BusinessExceptionMessages.CompanyNotFound);

            companyRepresentativeName = $"{company.AuthorizedName} {company.AuthorizedSurname}".Trim();
        }

        var stockItemId = request.StockItemId ?? entity.StockItemId;
        if (stockItemId is Guid selectedItem && selectedItem != Guid.Empty)
        {
            var error = await ServiceStockMaterial.ApplyAsync(entity, selectedItem, request.StockQuantity, unitOfWork.Stock, cancellationToken,
                request.DeductExistingStock, request.StockUsageUnit);
            if (error is not null)
                return Response<SubServiceDto>.Fail(error);
        }
        else
        {
            var error = await ServiceStockMaterial.RestoreAsync(entity, unitOfWork.Stock, cancellationToken);
            if (error is not null)
                return Response<SubServiceDto>.Fail(error);

            if (entity.StockItemId.HasValue)
                entity.SupplierId = null;

            entity.StockItemId = null;
            entity.StockQuantity = null;
            entity.StockUnit = null;
            entity.StockUsageUnit = null;
            entity.StockSaleUnitPrice = null;
            entity.StockPurchaseCost = null;
            entity.StockPurchaseUnitPrice = null;
            entity.Material = request.Material;
            entity.MaterialBrand = request.MaterialBrand;
            entity.MaterialCost = request.MaterialCost;
        }

        entity.Description = request.Description;
        entity.Cost = request.Cost;
        entity.Discount = request.Discount;
        entity.EmployeeId = employeeId;
        entity.CompanyRepresentativeName = companyRepresentativeName;
        entity.Operation = request.Operation;
        entity.OperationDate = request.OperationDate;

        entity.MarkAsUpdated(Guid.Parse(currentUser.Id!));
        mainServiceEntity.MarkAsUpdated(Guid.Parse(currentUser.Id!));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Sub service with id {Id} updated by user {UserId}", entity.Id, currentUser.Id);

        var resultDto = entity.FromEntity();
        resultDto.MainService = mainServiceEntity.MainServiceFromEntity();
        resultDto.Employee = employee?.EmployeeFromEntity();
        return Response<SubServiceDto>.Success(resultDto);
    }
}

