using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Moq;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Auth;
using SaiMoryaCaterers.Application.DTOs.Inquiries;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Infrastructure.Persistence;
using SaiMoryaCaterers.Infrastructure.Persistence.Seed;
using SaiMoryaCaterers.Infrastructure.Services;

namespace SaiMoryaCaterers.Tests.Inquiries;

public sealed class InquiryServiceTests
{
    private static (ApplicationDbContext Db, AuthService Auth, InquiryService Inquiry) CreateSut()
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
        return (db, auth, inquiry);
    }

    [Fact]
    public async Task CreateInquiryAsync_And_Isolation_WorksCorrectly()
    {
        var (db, auth, inquiryService) = CreateSut();

        var cust1 = await auth.RegisterCustomerAsync(new RegisterCustomerRequest(
            "Amit", "Deshmukh", "amit@example.com", "9820011111", null, null,
            "Line 1", null, "Pune", "Haveli", "Pune", "Maharashtra", "411001", "Pass@123", "Pass@123"), "127.0.0.1");

        var cust2 = await auth.RegisterCustomerAsync(new RegisterCustomerRequest(
            "Priya", "Kulkarni", "priya@example.com", "9820022222", null, null,
            "Line 2", null, "Satara", "Satara", "Satara", "Maharashtra", "415001", "Pass@123", "Pass@123"), "127.0.0.1");

        var weddingType = await db.FunctionTypes.FirstAsync(ft => ft.Name == "Wedding");

        var created = await inquiryService.CreateInquiryAsync(cust1.User.Id, new CreateInquiryRequest(
            "Deshmukh Wedding",
            weddingType.Id,
            new DateOnly(2027, 2, 10),
            new DateOnly(2027, 2, 11),
            null, null,
            "Shubham Lawns", "Karve Road", "Pune", "Haveli", "Pune", "Maharashtra", "411004", null,
            "Amit Deshmukh", "9820011111", null, 500, null, null,
            [
                new InquiryMealScheduleRequest(new DateOnly(2027, 2, 10), MealType.Breakfast, null, null, 200, null, FoodType.Vegetarian, false, false, null, null, null, []),
                new InquiryMealScheduleRequest(new DateOnly(2027, 2, 10), MealType.Dinner, null, null, 500, null, FoodType.Vegetarian, true, false, null, null, null, [])
            ],
            [new InquiryAdditionalServiceRequest("Serving staff", null)]));

        Assert.StartsWith("SMC-INQ-", created.InquiryNumber);
        Assert.Equal(2, created.MealSchedules.Count);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            inquiryService.GetInquiryByIdAsync(created.Id, cust2.User.Id, false));

        var staffView = await inquiryService.GetInquiryByIdAsync(created.Id, cust2.User.Id, true);
        Assert.Equal(created.Id, staffView.Id);
    }
}
