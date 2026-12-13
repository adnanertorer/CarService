using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Domain.Enums;
using Adoroid.CarService.Application.Common.Extensions;
using Adoroid.CarService.Application.Common.Reporting;
using Adoroid.CarService.Application.Features.MainServices.Dtos;
using Adoroid.CarService.Application.Features.MainServices.ExceptionMessages;
using Adoroid.CarService.Application.Features.MainServices.MapperExtensions;
using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Wrappers;
using Microsoft.Extensions.Logging;
using Poseidon.Core.Application.Contracts;

namespace Adoroid.CarService.Application.Features.MainServices.Commands.Update;

public record UpdateMainServiceCommand(Guid Id, Guid VehicleId, decimal Kilometer, DateTime ServiceDate, string? Description, int MainServiceStatus,
    ServiceInvoiceInput? Invoice = null)
    : IRequest<Response<MainServiceDto>>;

public class UpdateMainServiceCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser, ILogger<UpdateMainServiceCommandHandler> logger)
        : IRequestHandler<UpdateMainServiceCommand, Response<MainServiceDto>>
{
    public async Task<Response<MainServiceDto>> Handle(UpdateMainServiceCommand request, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(currentUser.Id!);

        var entity = await unitOfWork.MainServices.GetByIdWithVehiclesAsync(request.Id, false, cancellationToken);

        if (entity is null)
            return Response<MainServiceDto>.Fail(BusinessExceptionMessages.NotFound);

        var wasDone = entity.ServiceStatus == (int)MainServiceStatusEnum.Done;
        var completing = request.MainServiceStatus == (int)MainServiceStatusEnum.Done;
        var requestedDay = MainServiceCalendar.GetDay(request.ServiceDate);
        var oldDay = MainServiceCalendar.GetDay(entity.ServiceDate);
        if (entity.Invoice is not null && (!completing || request.VehicleId != entity.VehicleId || requestedDay != oldDay))
            return Response<MainServiceDto>.Fail(BusinessExceptionMessages.InvoicedServiceCannotChange);

        if (request.Invoice is not null && wasDone && entity.Invoice is not null)
            return request.Invoice.Matches(entity.Invoice)
                ? Response<MainServiceDto>.Success(entity.FromEntity())
                : Response<MainServiceDto>.Fail(BusinessExceptionMessages.InvoiceAlreadyIssued);

        if (request.Invoice is not null && (!completing || wasDone || request.VehicleId != entity.VehicleId))
            return Response<MainServiceDto>.Fail(BusinessExceptionMessages.InvoiceRequiresCompletion);

        if (wasDone && request.MainServiceStatus != (int)MainServiceStatusEnum.Done &&
            (await unitOfWork.CashAccounts.GetCollectionAsync(request.Id, cancellationToken))?.Collected > 0)
            return Response<MainServiceDto>.Fail(BusinessExceptionMessages.CollectedServiceCannotBeReopened);

        var oldKm = entity.Kilometers;
        var oldServiceDate = entity.ServiceDate;

        if (requestedDay < oldDay)
            return Response<MainServiceDto>.Fail(BusinessExceptionMessages.NewServiceDateBeforeOld);

        if (requestedDay != oldDay)
            entity.ServiceDate = MainServiceCalendar.StartOfDayUtc(requestedDay);
        entity.Description = request.Description;
        entity.VehicleId = request.VehicleId;
        entity.ServiceStatus = request.MainServiceStatus;
        entity.Kilometers = request.Kilometer;

        entity.MarkAsUpdated(userId);

        if (!wasDone && completing)
        {
            if (entity.Vehicle is null)
                return Response<MainServiceDto>.Fail(BusinessExceptionMessages.VehicleNotFound);

            decimal balance = 0;
            Guid? vehicleUserId = null;
            bool temporaryUser = false;

            if (entity.Vehicle.VehicleUsers is null || entity.Vehicle.VehicleUsers.Count == 0)
                return Response<MainServiceDto>.Fail(BusinessExceptionMessages.VehicleUserNotFound);

            vehicleUserId = entity.Vehicle.VehicleUsers!.FirstOrDefault(i => i.UserTypeId == (int)VehicleUserTypeEnum.Master)?.UserId;
            if(vehicleUserId is null)
            {
                vehicleUserId = entity.Vehicle.VehicleUsers!.FirstOrDefault(i => i.UserTypeId == (int)VehicleUserTypeEnum.Temporary)?.UserId;
                if(vehicleUserId is null)
                    return Response<MainServiceDto>.Fail(BusinessExceptionMessages.VehicleUserNotFound);
                temporaryUser = true;
            }

            if (request.Invoice is { } invoiceInput)
            {
                var seller = await unitOfWork.MainServices.GetInvoiceSellerAsync(entity.TenantId, cancellationToken);
                var buyer = await unitOfWork.MainServices.GetInvoiceBuyerAsync(vehicleUserId.Value, temporaryUser, cancellationToken);
                if (seller is null || buyer is null)
                    return Response<MainServiceDto>.Fail(BusinessExceptionMessages.InvoicePartiesMissing);

                var items = (await unitOfWork.SubServices.GetListByMainServiceIdAsync(entity.Id, true, cancellationToken)).ToList();
                if (items.Count == 0 || items.Any(item => item.Cost < (item.Discount ?? 0)))
                    return Response<MainServiceDto>.Fail(BusinessExceptionMessages.InvoiceLinesInvalid);

                var rates = invoiceInput.Lines?.ToDictionary(line => line.ServiceItemId, line => line.VatRate);
                if (rates is not null && (rates.Count != items.Count || items.Any(item => !rates.ContainsKey(item.Id))))
                    return Response<MainServiceDto>.Fail(BusinessExceptionMessages.InvoiceItemsChanged);

                var lines = items.OrderBy(item => item.OperationDate).ThenBy(item => item.Id)
                    .Select(item => ServiceInvoiceLine.FromPrice(item.Id, item.Operation, item.Cost - (item.Discount ?? 0),
                        rates is null ? invoiceInput.VatRate!.Value : rates[item.Id], invoiceInput.VatIncluded!.Value)
                        with { Material = ServiceInvoiceMaterial.FromService(item) }).ToList();
                entity.Invoice = new ServiceInvoice(ReportingPeriod.BusinessDate(DateTimeOffset.UtcNow), entity.Vehicle.Plate,
                    seller, buyer, invoiceInput.VatRate, invoiceInput.VatIncluded!.Value, lines);
                if (entity.Invoice.Total > 9_999_999_999_999_999.99m)
                    return Response<MainServiceDto>.Fail(BusinessExceptionMessages.InvoiceTotalLimitExceeded);

                entity.Cost = entity.Invoice.Total;
                entity.MaterialCost = items.Sum(item => item.MaterialCost ?? 0);
            }
            else
            {
                entity.Cost = await unitOfWork.SubServices.GetTotalPrice(request.Id, cancellationToken);
                entity.MaterialCost = await unitOfWork.SubServices.GetTotalMaterialCost(request.Id, cancellationToken);
            }

            balance = await unitOfWork.AccountTransactions.GetBalanceAsync(vehicleUserId.Value, cancellationToken);

            var accountTransaction = new AccountingTransaction();
            accountTransaction.Balance = balance + entity.Cost;
            accountTransaction.Claim = 0;
            accountTransaction.AccountOwnerId = vehicleUserId.Value;

            if (!temporaryUser)
            {
                accountTransaction.AccountOwnerType = (int)AccountOwnerTypeEnum.MobileUser;
            }
            else
            {
                accountTransaction.AccountOwnerType = (int)AccountOwnerTypeEnum.Customer;
            }
            accountTransaction.Debt = entity.Cost;
            accountTransaction.TransactionType = (int)TransactionTypeEnum.Payable;
            accountTransaction.TransactionDate = DateTime.UtcNow;
            accountTransaction.Description = $"Servis ücreti: {entity.Cost} TL. Araç: {entity.Vehicle.Plate} - {entity.Vehicle.Model} - {entity.Vehicle.Brand}";
            accountTransaction.MainServiceId = request.Id;

            await unitOfWork.AccountTransactions.AddAsync(accountTransaction, cancellationToken);

            logger.LogInformation("Accounting transaction created for main service completion. MainServiceId: {MainServiceId}, AccountOwnerId: {AccountOwnerId}, Amount: {Amount}", request.Id, vehicleUserId, entity.Cost);
        }

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);

            logger.LogInformation("MainService güncelleme işlemi başarılı oldu. Eski km: {OldKm}, Eski tarih: {OldServiceDate}, MainServiceId: {MainServiceId}", oldKm, oldServiceDate, request.Id);
        }
        catch(Exception ex)
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            const string errorMessage = "MainService güncelleme işlemi başarısız oldu. MainServiceId: {MainServiceId}";
            logger.LogError(ex, errorMessage, request.Id);
            return Response<MainServiceDto>.Fail(BusinessExceptionMessages.MainServiceUpdateError);
        }

        var resultDto = entity.FromEntity();
       
        return Response<MainServiceDto>.Success(resultDto);
    }
}
