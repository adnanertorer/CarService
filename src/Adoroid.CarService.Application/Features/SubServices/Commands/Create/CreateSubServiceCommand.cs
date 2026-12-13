using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Features.SubServices.Dtos;
using Adoroid.CarService.Application.Features.SubServices.ExceptionMessages;
using Adoroid.CarService.Application.Features.SubServices.MapperExtensions;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Wrappers;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.SubServices.Commands.Create;

public record CreateSubServiceCommand(Guid MainServiceId, string Operation, Guid? EmployeeId, DateTime OperationDate, string? Description,
    string? Material, string? MaterialBrand, decimal? MaterialCost, Guid? SupplierId, decimal? Discount, decimal Cost,
    Guid? StockItemId = null, decimal? StockQuantity = null, string? StockUsageUnit = null) : IRequest<Response<SubServiceDto>>;

public class CreateSubServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser,
    ILogger<CreateSubServiceCommandHandler> logger)
    : IRequestHandler<CreateSubServiceCommand, Response<SubServiceDto>>
{
 
    public async Task<Response<SubServiceDto>> Handle(CreateSubServiceCommand request, CancellationToken cancellationToken)
    {
        var mainServiceEntity = await unitOfWork.MainServices.GetByIdAsync(request.MainServiceId, false, cancellationToken);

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

        string? companyRepresentativeName = null;
        if (!employeeId.HasValue)
        {
            var company = await unitOfWork.Companies.GetByIdAsync(mainServiceEntity.TenantId, cancellationToken);
            if (company is null)
                return Response<SubServiceDto>.Fail(BusinessExceptionMessages.CompanyNotFound);

            companyRepresentativeName = $"{company.AuthorizedName} {company.AuthorizedSurname}".Trim();
        }

        var entity = new SubService
        {
            Id = Guid.NewGuid(),
            Cost = request.Cost,
            Description = request.Description,
            Discount = request.Discount,
            EmployeeId = employeeId,
            CompanyRepresentativeName = companyRepresentativeName,
            MainServiceId = request.MainServiceId,
            MaterialBrand = request.MaterialBrand,
            Material = request.Material,
            Operation = request.Operation,
            OperationDate = request.OperationDate,
            MaterialCost = request.MaterialCost
        };

        if (request.StockItemId is Guid stockItemId && stockItemId != Guid.Empty)
        {
            var error = await ServiceStockMaterial.ApplyAsync(entity, stockItemId, request.StockQuantity, unitOfWork.Stock, cancellationToken,
                requestedUnit: request.StockUsageUnit);
            if (error is not null)
                return Response<SubServiceDto>.Fail(error);
        }

        mainServiceEntity.MarkAsUpdated(Guid.Parse(currentUser.Id!));

        var result = await unitOfWork.SubServices.AddAsync(entity, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("New sub service created with id {Id} for main service {MainServiceId} by user {UserId}", result.Id, mainServiceEntity.Id, currentUser.Id);

        var resultDto = result.FromEntity();
        resultDto.MainService = mainServiceEntity.MainServiceFromEntity();
        resultDto.Employee = employee?.EmployeeFromEntity();

        return Response<SubServiceDto>.Success(resultDto);
    }
}
