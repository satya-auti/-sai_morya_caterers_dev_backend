using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Kirana;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;
using SaiMoryaCaterers.Infrastructure.Persistence;
using SaiMoryaCaterers.Infrastructure.Persistence.Seed;
using SaiMoryaCaterers.Infrastructure.Services;

namespace SaiMoryaCaterers.Tests.Kirana;

public sealed class KiranaServiceTests
{
    private static (ApplicationDbContext Db, KiranaService Kirana, PdfExportService Pdf, ExcelExportService Excel) CreateSut()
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

        return (db, new KiranaService(db, dateTime), new PdfExportService(), new ExcelExportService());
    }

    [Fact]
    public async Task GenerateForOrderAsync_CalculatesAndCombinesIngredients_AndProtectsManualEdits()
    {
        var (db, kiranaService, pdfService, excelService) = CreateSut();
        var order = await db.Orders.FirstAsync(o => o.OrderNumber == "SMC-ORD-2026-0001");
        var adminId = await db.Users.Select(u => u.Id).FirstAsync();

        var generated = await kiranaService.GenerateForOrderAsync(order.Id, adminId);

        Assert.Equal(1, generated.VersionNumber);
        Assert.NotEmpty(generated.Items);
        Assert.True(generated.TotalEstimatedCost > 0);

        // Rice for 500 guests: (500/100)*12 * 1.02 = 61.2 kg, minus 10 kg stock = 51.2 kg to purchase
        var riceItem = generated.Items.First(i => i.IngredientName == "Basmati Rice");
        Assert.Equal(61.2m, riceItem.CalculatedQuantity);
        Assert.Equal(51.2m, riceItem.PurchaseQuantity);

        // Manual edit protection
        await kiranaService.UpdateItemAsync(generated.Id, riceItem.Id, adminId, new UpdateKiranaItemRequest(
            5m, riceItem.EstimatedUnitRate, riceItem.EstimatedUnitRate, KiranaPurchaseStatus.Pending, null, "Extra buffer"));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            kiranaService.GenerateForOrderAsync(order.Id, adminId, forceOverwrite: false));

        var regenerated = await kiranaService.GenerateForOrderAsync(order.Id, adminId, forceOverwrite: true);
        Assert.Equal(2, regenerated.VersionNumber);

        // Exports
        Assert.True(pdfService.GenerateKiranaPdf(regenerated, includeFinancials: true).Length > 100);
        Assert.True(pdfService.GenerateKiranaPdf(regenerated, includeFinancials: false).Length > 100);
        Assert.True(excelService.GenerateKiranaExcel(regenerated, includeFinancials: true).Length > 100);

        var customerExport = await kiranaService.GetCustomerKiranaExportAsync(order.Id);
        Assert.NotEmpty(customerExport.MealMenus);
        Assert.NotEmpty(customerExport.Items);
        Assert.True(pdfService.GenerateCustomerKiranaPdf(customerExport).Length > 100);
    }
}
