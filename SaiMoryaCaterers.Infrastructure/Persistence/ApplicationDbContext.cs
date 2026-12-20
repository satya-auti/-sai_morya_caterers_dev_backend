using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Entities;

namespace SaiMoryaCaterers.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeService _dateTimeService;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUserService currentUserService,
        IDateTimeService dateTimeService)
        : base(options)
    {
        _currentUserService = currentUserService;
        _dateTimeService = dateTimeService;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<ManagerProfile> ManagerProfiles => Set<ManagerProfile>();
    public DbSet<EmployeeProfile> EmployeeProfiles => Set<EmployeeProfile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<FunctionType> FunctionTypes => Set<FunctionType>();
    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
    public DbSet<FoodItem> FoodItems => Set<FoodItem>();
    public DbSet<MenuPackage> MenuPackages => Set<MenuPackage>();
    public DbSet<MenuPackageItem> MenuPackageItems => Set<MenuPackageItem>();
    public DbSet<Inquiry> Inquiries => Set<Inquiry>();
    public DbSet<InquiryMealSchedule> InquiryMealSchedules => Set<InquiryMealSchedule>();
    public DbSet<InquiryMealMenuItem> InquiryMealMenuItems => Set<InquiryMealMenuItem>();
    public DbSet<InquiryAdditionalService> InquiryAdditionalServices => Set<InquiryAdditionalService>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<QuotationItem> QuotationItems => Set<QuotationItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderMealSchedule> OrderMealSchedules => Set<OrderMealSchedule>();
    public DbSet<OrderMenuItem> OrderMenuItems => Set<OrderMenuItem>();
    public DbSet<OrderAdditionalService> OrderAdditionalServices => Set<OrderAdditionalService>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<MeasurementUnit> MeasurementUnits => Set<MeasurementUnit>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<KiranaList> KiranaLists => Set<KiranaList>();
    public DbSet<KiranaListItem> KiranaListItems => Set<KiranaListItem>();
    public DbSet<KiranaListVersion> KiranaListVersions => Set<KiranaListVersion>();
    public DbSet<EmployeeAssignment> EmployeeAssignments => Set<EmployeeAssignment>();
    public DbSet<EmployeeAttendance> EmployeeAttendances => Set<EmployeeAttendance>();
    public DbSet<CustomerPayment> CustomerPayments => Set<CustomerPayment>();
    public DbSet<EmployeePayment> EmployeePayments => Set<EmployeePayment>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<OrderExpense> OrderExpenses => Set<OrderExpense>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<CustomerFeedback> CustomerFeedbacks => Set<CustomerFeedback>();
    public DbSet<BusinessSetting> BusinessSettings => Set<BusinessSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = _dateTimeService.UtcNow;
        var currentUserId = _currentUserService.UserId;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.CreatedBy ??= currentUserId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.ModifiedAtUtc = now;
                entry.Entity.ModifiedBy = currentUserId;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        => Database.BeginTransactionAsync(cancellationToken);
}
