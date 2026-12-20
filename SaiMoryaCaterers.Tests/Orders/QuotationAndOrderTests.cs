using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Moq;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Auth;
using SaiMoryaCaterers.Application.DTOs.Inquiries;
using SaiMoryaCaterers.Application.DTOs.Quotations;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Infrastructure.Persistence;
using SaiMoryaCaterers.Infrastructure.Persistence.Seed;
using SaiMoryaCaterers.Infrastructure.Services;

namespace SaiMoryaCaterers.Tests.Orders;

public sealed class QuotationAndOrderTests
{
    private static (ApplicationDbContext Db, AuthService Auth, InquiryService Inquiry, QuotationService Quotation, PdfExportService Pdf) CreateSut()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var currentUser = new Mock<ICurrentUserService>();
        var dateTime = new DateTimeService();
        var db = new ApplicationDbContext(options, currentUser.Object, dateTime);
        var hasher = new PasswordHasher<User>();

        DatabaseSeeder.SeedAsync(db, hasher).GetAwaiter().GetResult();

        var jwt = new JwtTokenGenerator(
            Options.Create(new JwtSettings
            {
                SecretKey = "Unit_Test_Super_Secret_Key_With_32_Plus_Chars!",
                Issuer = "Test",
                Audience = "Test"
            }),
            dateTime);

        var auth = new AuthService(db, hasher, jwt, dateTime, new Mock<IEmailService>().Object);
        var inquiry = new InquiryService(db, dateTime);
        var order = new OrderService(db, dateTime);
        var quotation = new QuotationService(db, dateTime, order);
        var pdf = new PdfExportService();
        return (db, auth, inquiry, quotation, pdf);
    }

    [Fact]
    public async Task QuotationLifecycle_ToOrder_And_PdfGeneration_Succeeds()
    {
        var (db, auth, inquiryService, quotationService, pdfService) = CreateSut();

        var cust = await auth.RegisterCustomerAsync(new RegisterCustomerRequest(
            "Vikram", "Shinde", "vikram@example.com", "9820033333", null, null,
            "JM Road", null, "Pune", "Haveli", "Pune", "Maharashtra", "411004", "Pass@123", "Pass@123"), "127.0.0.1");

        var weddingType = await db.FunctionTypes.FirstAsync(ft => ft.Name == "Wedding");

        var inquiry = await inquiryService.CreateInquiryAsync(cust.User.Id, new CreateInquiryRequest(
            "Shinde Wedding", weddingType.Id, new DateOnly(2027, 3, 15), new DateOnly(2027, 3, 15),
            null, null, "Royal Lawns", "Baner", "Pune", "Haveli", "Pune", "Maharashtra", "411045", null,
            "Vikram Shinde", "9820033333", null, 300, null, null,
            [new InquiryMealScheduleRequest(new DateOnly(2027, 3, 15), MealType.Lunch, null, null, 300, null, FoodType.Vegetarian, false, false, null, null, null, [])],
            []));

        var staffId = Guid.NewGuid();
        var quotation = await quotationService.CreateQuotationAsync(staffId, new CreateQuotationRequest(
            inquiry.CustomerId,
            inquiry.Id,
            new DateOnly(2027, 3, 1),
            0m, 5000m, 2000m, 0m, 0m, 1000m, 0m, 50000m,
            "50% advance", null,
            [new QuotationItemRequest(new DateOnly(2027, 3, 15), MealType.Lunch, "Lunch Package", null, 300, 450m)]));

        Assert.Equal(135000m, quotation.Subtotal);
        Assert.Equal(141000m, quotation.FinalAmount);

        await quotationService.SendQuotationAsync(quotation.Id);
        await quotationService.RespondToQuotationAsync(quotation.Id, cust.User.Id, new CustomerQuotationActionRequest(true, false, "Approved"));

        var order = await quotationService.ConvertToOrderAsync(quotation.Id, staffId);
        Assert.StartsWith("SMC-ORD-", order.OrderNumber);
        Assert.Single(order.MealSchedules);

        var quotePdf = pdfService.GenerateQuotationPdf(quotation);
        var orderPdf = pdfService.GenerateOrderSummaryPdf(order);
        Assert.True(quotePdf.Length > 100);
        Assert.True(orderPdf.Length > 100);
    }
}
