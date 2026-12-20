using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Infrastructure.Persistence;
using SaiMoryaCaterers.Infrastructure.Services;

namespace SaiMoryaCaterers.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(3);
            }));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.AddSingleton<IDateTimeService, DateTimeService>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IFunctionTypeService, FunctionTypeService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IInquiryService, InquiryService>();
        services.AddScoped<IQuotationService, QuotationService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddSingleton<IPdfExportService, PdfExportService>();
        services.AddSingleton<IExcelExportService, ExcelExportService>();
        services.AddScoped<IIngredientService, IngredientService>();
        services.AddScoped<IRecipeService, RecipeService>();
        services.AddScoped<IKiranaService, KiranaService>();
        services.AddScoped<IWorkforceService, WorkforceService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IOperationsService, OperationsService>();
        services.AddScoped<IDashboardAndReportService, DashboardAndReportService>();

        return services;
    }
}
