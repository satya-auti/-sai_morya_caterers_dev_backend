using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Operations;
using SaiMoryaCaterers.Application.DTOs.Orders;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;
using SaiMoryaCaterers.Infrastructure.Persistence;
using SaiMoryaCaterers.Infrastructure.Persistence.Seed;
using SaiMoryaCaterers.Infrastructure.Services;

namespace SaiMoryaCaterers.Tests.Operations;

public sealed class Phase6OperationsTests
{
    private static (ApplicationDbContext Db, WorkforceService Workforce, PaymentService Payments, OperationsService Ops) CreateSut()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var currentUser = new Mock<ICurrentUserService>();
        var dateTime = new DateTimeService();
        var db = new ApplicationDbContext(options, currentUser.Object, dateTime);
        var hasher = new PasswordHasher<User>();

        DatabaseSeeder.SeedAsync(db, hasher, seedDemoData: true).GetAwaiter().GetResult();

        return (
            db,
            new WorkforceService(db),
            new PaymentService(db, dateTime),
            new OperationsService(db, dateTime));
    }

    [Fact]
    public async Task EmployeeAssignment_DetectsOverlap_AndPreservesHistoricalRate()
    {
        var (db, workforce, _, _) = CreateSut();
        var emp = await db.EmployeeProfiles.FirstAsync();
        var ord1 = await db.Orders.FirstAsync(o => o.OrderNumber == "SMC-ORD-2026-0001");
        var ord2 = await db.Orders.FirstAsync(o => o.OrderNumber == "SMC-ORD-2026-0002");

        var a1 = await workforce.AssignEmployeeAsync(new CreateAssignmentRequest(
            ord1.Id, emp.Id, "Head Cook", new DateOnly(2027, 2, 10), null, null, "Pune", null, null, 200m, 0m, null));

        Assert.False(a1.HasOverlapWarning);
        Assert.Equal(emp.DefaultDailyRate, a1.DailyRate);

        var a2 = await workforce.AssignEmployeeAsync(new CreateAssignmentRequest(
            ord2.Id, emp.Id, "Head Cook", new DateOnly(2027, 2, 10), null, null, "Satara", null, null, 0m, 0m, null));

        Assert.True(a2.HasOverlapWarning);
    }

    [Fact]
    public async Task CustomerPayment_And_Reversal_UpdatesOrderStatusAndAuditLog()
    {
        var (db, _, payments, _) = CreateSut();
        var order = await db.Orders.FirstAsync(o => o.OrderNumber == "SMC-ORD-2026-0002");
        var adminId = await db.Users.Select(u => u.Id).FirstAsync();

        var p1 = await payments.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest(
            order.Id, PaymentType.BookingAdvance, 20000m, PaymentMethodType.UPI, "UPI123", null, null, TransactionStatus.Confirmed, "Advance"), adminId);

        var summary = await payments.GetOrderPaymentsAsync(order.Id, adminId, true);
        Assert.Equal(20000m, summary.TotalConfirmedPaid);
        Assert.Equal(OrderPaymentStatus.PartiallyPaid, summary.PaymentStatus);

        await payments.ReverseCustomerPaymentAsync(p1.Id, adminId, "Cheque bounced");
        var afterReverse = await payments.GetOrderPaymentsAsync(order.Id, adminId, true);
        Assert.Equal(0m, afterReverse.TotalConfirmedPaid);
        Assert.Equal(OrderPaymentStatus.Unpaid, afterReverse.PaymentStatus);
        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "ReverseCustomerPayment"));
    }

    [Fact]
    public async Task InventoryConsumption_DeductsStock_AndThrowsWhenInsufficient()
    {
        var (db, _, _, ops) = CreateSut();
        var rice = await db.Ingredients.FirstAsync(i => i.Name == "Basmati Rice");
        var initialStock = rice.AvailableStockQuantity;

        await ops.RecordInventoryTransactionAsync(new RecordInventoryTransactionRequest(
            rice.Id, null, null, InventoryTransactionType.StockConsumed, 5m, MeasurementUnitType.Kilogram, 95m, null, null, "Used in event"));

        var updatedRice = await db.Ingredients.FirstAsync(i => i.Id == rice.Id);
        Assert.Equal(initialStock - 5m, updatedRice.AvailableStockQuantity);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            ops.RecordInventoryTransactionAsync(new RecordInventoryTransactionRequest(
                rice.Id, null, null, InventoryTransactionType.StockConsumed, 9999m, MeasurementUnitType.Kilogram, 95m, null, null, "Too much")));
    }

    [Fact]
    public async Task ManualOrder_And_PaymentReceiptPdf_Succeeds()
    {
        var (db, _, payments, _) = CreateSut();
        var dateTime = new DateTimeService();
        var orderService = new OrderService(db, dateTime);
        var pdfService = new PdfExportService();

        var customer = await db.CustomerProfiles.FirstAsync();
        var ft = await db.FunctionTypes.FirstAsync();
        var adminId = await db.Users.Select(u => u.Id).FirstAsync();

        var order = await orderService.CreateManualOrderAsync(new CreateManualOrderRequest(
            customer.Id, "Manual Catering Order", ft.Id,
            new DateOnly(2027, 4, 10), new DateOnly(2027, 4, 10),
            "City Hall", "MG Road", "Pune", "Haveli", "Pune", "Maharashtra", "411001",
            "Amit", "9820011111", 250, 0m, 0m, 25000m, OrderStatus.Confirmed,
            [new CreateManualOrderMealRequest(new DateOnly(2027, 4, 10), MealType.Lunch, 250, null, 400m, FoodType.Vegetarian, [])]),
            adminId);

        Assert.StartsWith("SMC-ORD-", order.OrderNumber);
        Assert.Equal(100000m, order.TotalAmount);

        var pay = await payments.RecordCustomerPaymentAsync(new RecordCustomerPaymentRequest(
            order.Id, PaymentType.BookingAdvance, 25000m, PaymentMethodType.UPI, "UPI999", null, null, TransactionStatus.Confirmed, "Advance"), adminId);

        var receiptBytes = pdfService.GenerateCustomerPaymentReceiptPdf(pay);
        Assert.True(receiptBytes.Length > 100);
    }
}
