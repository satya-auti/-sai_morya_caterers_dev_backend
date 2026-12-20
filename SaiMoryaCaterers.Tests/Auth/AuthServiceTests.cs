using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Moq;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Auth;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;
using SaiMoryaCaterers.Infrastructure.Persistence;
using SaiMoryaCaterers.Infrastructure.Persistence.Seed;
using SaiMoryaCaterers.Infrastructure.Services;

namespace SaiMoryaCaterers.Tests.Auth;

public sealed class AuthServiceTests
{
    private static (ApplicationDbContext Db, AuthService Service) CreateSut()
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

        var jwtGenerator = new JwtTokenGenerator(
            Options.Create(new JwtSettings
            {
                SecretKey = "Unit_Test_Super_Secret_Key_With_32_Plus_Chars!",
                Issuer = "TestIssuer",
                Audience = "TestAudience",
                AccessTokenExpirationMinutes = 30,
                RefreshTokenExpirationDays = 7
            }),
            dateTime);

        var emailService = new Mock<IEmailService>();
        var service = new AuthService(db, hasher, jwtGenerator, dateTime, emailService.Object);
        return (db, service);
    }

    [Fact]
    public async Task RegisterCustomerAsync_CreatesCustomerUserAndProfile()
    {
        var (db, service) = CreateSut();
        var request = new RegisterCustomerRequest(
            "Ramesh", "Patil", "ramesh@example.com", "9820012345", null, null,
            "MG Road", null, "Pune", "Haveli", "Pune", "Maharashtra", "411001",
            "Pass@123", "Pass@123");

        var response = await service.RegisterCustomerAsync(request, "127.0.0.1");

        Assert.NotEmpty(response.AccessToken);
        Assert.Contains("Customer", response.User.Roles);
        Assert.Equal(1, await db.CustomerProfiles.CountAsync());
    }

    [Fact]
    public async Task RegisterCustomerAsync_DuplicateEmail_ThrowsBusinessRuleException()
    {
        var (_, service) = CreateSut();
        var request = new RegisterCustomerRequest(
            "Ramesh", "Patil", "ramesh@example.com", "9820012345", null, null,
            "MG Road", null, "Pune", "Haveli", "Pune", "Maharashtra", "411001",
            "Pass@123", "Pass@123");

        await service.RegisterCustomerAsync(request, "127.0.0.1");

        var duplicate = request with { PrimaryMobile = "9820099999" };
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.RegisterCustomerAsync(duplicate, "127.0.0.1"));
    }

    [Fact]
    public async Task LoginAsync_FiveFailedAttempts_LocksAccount()
    {
        var (db, service) = CreateSut();
        var request = new RegisterCustomerRequest(
            "Suresh", "Joshi", "suresh@example.com", "9820054321", null, null,
            "FC Road", null, "Pune", "Haveli", "Pune", "Maharashtra", "411004",
            "Pass@123", "Pass@123");

        await service.RegisterCustomerAsync(request, "127.0.0.1");

        for (var i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.LoginAsync(new LoginRequest("suresh@example.com", "WrongPass"), "127.0.0.1", "xUnit"));
        }

        var user = await db.Users.FirstAsync(u => u.Email == "suresh@example.com");
        Assert.Equal(AccountStatus.Locked, user.Status);
        Assert.NotNull(user.LockoutEndUtc);
    }
}
