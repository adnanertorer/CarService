using Adoroid.CarService.Application.Common.Abstractions;
using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Adoroid.CarService.Application.Common.Enums;
using Adoroid.CarService.Application.Features.MainServices.Commands.Update;
using Adoroid.CarService.Application.Features.MainServices.Commands.Update.Validators;
using Adoroid.CarService.Application.Features.MainServices.Dtos;
using Adoroid.CarService.Domain.Entities;
using Adoroid.CarService.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Text.Json;

namespace Adoroid.CarService.Application.Tests.AccountTransactionTests;

public class ServiceInvoiceCompletionTests
{
    [Theory]
    [InlineData(true, 1037.88, 162.12, 1200)]
    [InlineData(false, 1200, 190, 1390)]
    [InlineData(null, 0, 0, 1200)]
    public async Task CompletionRecordsTheInvoiceTotalAsTheCustomerDebt(bool? vatIncluded, double net, double vat, int total)
    {
        var tenantId = Guid.NewGuid();
        var buyerId = Guid.NewGuid();
        var vehicleId = Guid.NewGuid();
        var service = new MainService
        {
            Id = Guid.NewGuid(), VehicleId = vehicleId, ServiceDate = DateTime.UtcNow,
            Vehicle = new Vehicle
            {
                Id = vehicleId, Plate = "48 ABC 123",
                VehicleUsers = [new VehicleUser { UserId = buyerId, UserTypeId = (int)VehicleUserTypeEnum.Temporary }]
            }
        };
        service.AssignTenant(tenantId);
        var unit = new Mock<IUnitOfWork> { DefaultValue = DefaultValue.Mock };
        unit.Setup(work => work.MainServices.GetByIdWithVehiclesAsync(service.Id, false, default)).ReturnsAsync(service);
        unit.Setup(work => work.MainServices.GetInvoiceSellerAsync(tenantId, default))
            .ReturnsAsync(new InvoiceParty("Servis", null, null, null, null, null, null, null));
        unit.Setup(work => work.MainServices.GetInvoiceBuyerAsync(buyerId, true, default))
            .ReturnsAsync(new InvoiceParty("Müşteri", null, null, null, null, null, null, null));
        var maintenance = new SubService
        {
            Id = Guid.NewGuid(), Cost = 800, Discount = 100, Operation = "Yağ değişimi",
            Material = "10W40", MaterialBrand = "Liqui Moly", StockQuantity = 0.5m, StockUnit = "litre", StockUsageUnit = "cl"
        };
        var diagnostics = new SubService { Id = Guid.NewGuid(), Cost = 500, Operation = "Arıza tespiti" };
        unit.Setup(work => work.SubServices.GetListByMainServiceIdAsync(service.Id, true, default)).ReturnsAsync([maintenance, diagnostics]);
        unit.Setup(work => work.SubServices.GetTotalPrice(service.Id, default)).ReturnsAsync(1200);
        var actor = Guid.NewGuid().ToString();
        var currentUser = Mock.Of<ICurrentUser>(user => user.Id == actor);
        var handler = new UpdateMainServiceCommandHandler(unit.Object, currentUser, NullLogger<UpdateMainServiceCommandHandler>.Instance);
        var options = vatIncluded.HasValue ? new ServiceInvoiceInput(null, vatIncluded,
            [new(maintenance.Id, ServiceInvoiceVatRate.TwentyPercent), new(diagnostics.Id, ServiceInvoiceVatRate.TenPercent)]) : null;
        var command = new UpdateMainServiceCommand(service.Id, vehicleId, 0, service.ServiceDate, null, (int)MainServiceStatusEnum.Done, options);

        var response = await handler.Handle(command, default);
        Assert.True(response.Succeeded);
        Assert.Equal(total, service.Cost);
        Assert.Equal(vatIncluded.HasValue, response.Data?.HasInvoice);
        if (vatIncluded.HasValue)
        {
            Assert.NotNull(service.Invoice);
            Assert.Equal((decimal)net, service.Invoice.NetAmount);
            Assert.Equal((decimal)vat, service.Invoice.VatAmount);
            Assert.Equal(total, service.Invoice.Total);
            Assert.Equal(2, service.Invoice.Lines.Count);
            var material = service.Invoice.Lines.Single(line => line.ServiceItemId == maintenance.Id).Material;
            Assert.Equal(new ServiceInvoiceMaterial("10W40", "Liqui Moly", 50m, "cl"), material);
            Assert.Null(service.Invoice.Lines.Single(line => line.ServiceItemId == diagnostics.Id).Material);
            Assert.Equal(ServiceInvoiceVatRate.TwentyPercent, service.Invoice.Lines.Single(line => line.ServiceItemId == maintenance.Id).VatRate);
            Assert.Equal(ServiceInvoiceVatRate.TenPercent, service.Invoice.Lines.Single(line => line.ServiceItemId == diagnostics.Id).VatRate);
            Assert.True((await handler.Handle(command, default)).Succeeded);
            Assert.False((await handler.Handle(command with {
                Invoice = new ServiceInvoiceInput(null, vatIncluded,
                    [new(maintenance.Id, ServiceInvoiceVatRate.OnePercent), new(diagnostics.Id, ServiceInvoiceVatRate.TenPercent)])
            }, default)).Succeeded);
        }
        else
        {
            Assert.Null(service.Invoice);
        }
        unit.Verify(work => work.AccountTransactions.AddAsync(
            It.Is<AccountingTransaction>(entry => entry.Debt == total && entry.AccountOwnerId == buyerId && entry.MainServiceId == service.Id),
            default), Times.Once);
    }

    [Theory]
    [InlineData(15, true)]
    [InlineData(20, null)]
    public void CompletionRejectsInvalidOrIncompleteVatOptions(int rate, bool? included)
    {
        var command = new UpdateMainServiceCommand(Guid.NewGuid(), Guid.NewGuid(), 0, DateTime.UtcNow, null,
            (int)MainServiceStatusEnum.Done, new ServiceInvoiceInput((ServiceInvoiceVatRate)rate, included));
        Assert.False(new UpdateMainServiceCommandValidator().Validate(command).IsValid);
    }

    [Fact]
    public void CompletionRejectsDuplicateLineRates()
    {
        var id = Guid.NewGuid();
        var options = new ServiceInvoiceInput(null, true,
            [new(id, ServiceInvoiceVatRate.OnePercent), new(id, ServiceInvoiceVatRate.TenPercent)]);
        var command = new UpdateMainServiceCommand(Guid.NewGuid(), Guid.NewGuid(), 0, DateTime.UtcNow, null,
            (int)MainServiceStatusEnum.Done, options);
        Assert.False(new UpdateMainServiceCommandValidator().Validate(command).IsValid);
    }

    [Fact]
    public void PreviouslyIssuedInvoiceRetainsItsOriginalRateAndAmounts()
    {
        var invoice = JsonSerializer.Deserialize<ServiceInvoice>("""
            {"Date":"2026-12-12","Seller":{"Name":"Servis"},"Buyer":{"Name":"Müşteri"},
             "VatRate":20,"VatIncluded":true,"Lines":[{"Description":"Bakım","NetAmount":100,"VatAmount":20}]}
            """);
        Assert.NotNull(invoice);
        var line = Assert.Single(invoice.Lines);
        Assert.Equal(ServiceInvoiceVatRate.TwentyPercent, line.VatRate ?? invoice.VatRate);
        Assert.Equal(120m, invoice.Total);
        Assert.True(new ServiceInvoiceInput(ServiceInvoiceVatRate.TwentyPercent, true).Matches(invoice));
    }
}
