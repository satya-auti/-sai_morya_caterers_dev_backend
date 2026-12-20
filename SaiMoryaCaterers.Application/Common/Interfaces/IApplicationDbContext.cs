using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SaiMoryaCaterers.Domain.Entities;

namespace SaiMoryaCaterers.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<LoginHistory> LoginHistories { get; }
    DbSet<CustomerProfile> CustomerProfiles { get; }
    DbSet<ManagerProfile> ManagerProfiles { get; }
    DbSet<EmployeeProfile> EmployeeProfiles { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<FunctionType> FunctionTypes { get; }
    DbSet<MenuCategory> MenuCategories { get; }
    DbSet<FoodItem> FoodItems { get; }
    DbSet<MenuPackage> MenuPackages { get; }
    DbSet<MenuPackageItem> MenuPackageItems { get; }
    DbSet<Inquiry> Inquiries { get; }
    DbSet<InquiryMealSchedule> InquiryMealSchedules { get; }
    DbSet<InquiryMealMenuItem> InquiryMealMenuItems { get; }
    DbSet<InquiryAdditionalService> InquiryAdditionalServices { get; }
    DbSet<Quotation> Quotations { get; }
    DbSet<QuotationItem> QuotationItems { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderMealSchedule> OrderMealSchedules { get; }
    DbSet<OrderMenuItem> OrderMenuItems { get; }
    DbSet<OrderAdditionalService> OrderAdditionalServices { get; }
    DbSet<OrderStatusHistory> OrderStatusHistories { get; }
    DbSet<MeasurementUnit> MeasurementUnits { get; }
    DbSet<Ingredient> Ingredients { get; }
    DbSet<Recipe> Recipes { get; }
    DbSet<RecipeIngredient> RecipeIngredients { get; }
    DbSet<KiranaList> KiranaLists { get; }
    DbSet<KiranaListItem> KiranaListItems { get; }
    DbSet<KiranaListVersion> KiranaListVersions { get; }
    DbSet<EmployeeAssignment> EmployeeAssignments { get; }
    DbSet<EmployeeAttendance> EmployeeAttendances { get; }
    DbSet<CustomerPayment> CustomerPayments { get; }
    DbSet<EmployeePayment> EmployeePayments { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<InventoryTransaction> InventoryTransactions { get; }
    DbSet<OrderExpense> OrderExpenses { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<CustomerFeedback> CustomerFeedbacks { get; }
    DbSet<BusinessSetting> BusinessSettings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
