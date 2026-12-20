using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaiMoryaCaterers.Domain.Entities;

namespace SaiMoryaCaterers.Infrastructure.Persistence.Configurations;

public class EmployeeAssignmentConfiguration : IEntityTypeConfiguration<EmployeeAssignment>
{
    public void Configure(EntityTypeBuilder<EmployeeAssignment> builder)
    {
        builder.ToTable("EmployeeAssignments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RoleForEvent).HasMaxLength(120).IsRequired();
        builder.Property(x => x.AssignedLocation).HasMaxLength(250).IsRequired();
        builder.Property(x => x.DailyRate).HasPrecision(18, 2);
        builder.Property(x => x.OvertimeRate).HasPrecision(18, 2);
        builder.Property(x => x.TravelAllowance).HasPrecision(18, 2);
        builder.Property(x => x.AdditionalAllowance).HasPrecision(18, 2);
        builder.Property(x => x.TotalEstimatedPayment).HasPrecision(18, 2);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => new { x.EmployeeId, x.WorkDate });
        builder.HasIndex(x => x.OrderId);

        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class EmployeeAttendanceConfiguration : IEntityTypeConfiguration<EmployeeAttendance>
{
    public void Configure(EntityTypeBuilder<EmployeeAttendance> builder)
    {
        builder.ToTable("EmployeeAttendance");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TotalWorkingHours).HasPrecision(6, 2);
        builder.Property(x => x.OvertimeHours).HasPrecision(6, 2);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => new { x.EmployeeId, x.OrderId, x.WorkDate }).IsUnique();
        builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CustomerPaymentConfiguration : IEntityTypeConfiguration<CustomerPayment>
{
    public void Configure(EntityTypeBuilder<CustomerPayment> builder)
    {
        builder.ToTable("CustomerPayments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.PaymentReferenceNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.TransactionReference).HasMaxLength(120);
        builder.Property(x => x.ChequeNumber).HasMaxLength(50);
        builder.Property(x => x.BankName).HasMaxLength(120);
        builder.Property(x => x.PaymentProofUrl).HasMaxLength(500);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => x.PaymentReferenceNumber).IsUnique();
        builder.HasIndex(x => x.OrderId);
        builder.HasIndex(x => x.CustomerId);

        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class EmployeePaymentConfiguration : IEntityTypeConfiguration<EmployeePayment>
{
    public void Configure(EntityTypeBuilder<EmployeePayment> builder)
    {
        builder.ToTable("EmployeePayments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.PaymentReferenceNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.SalaryPeriod).HasMaxLength(50);
        builder.Property(x => x.BasicAmount).HasPrecision(18, 2);
        builder.Property(x => x.OvertimeAmount).HasPrecision(18, 2);
        builder.Property(x => x.Allowances).HasPrecision(18, 2);
        builder.Property(x => x.Bonus).HasPrecision(18, 2);
        builder.Property(x => x.Deductions).HasPrecision(18, 2);
        builder.Property(x => x.AdvanceAdjustment).HasPrecision(18, 2);
        builder.Property(x => x.NetPayableAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.PendingAmount).HasPrecision(18, 2);
        builder.Property(x => x.TransactionReference).HasMaxLength(120);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => x.PaymentReferenceNumber).IsUnique();
        builder.HasIndex(x => x.EmployeeOrManagerUserId);

        builder.HasOne(x => x.EmployeeOrManagerUser).WithMany().HasForeignKey(x => x.EmployeeOrManagerUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RelatedOrder).WithMany().HasForeignKey(x => x.RelatedOrderId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.CompanyName).HasMaxLength(200);
        builder.Property(x => x.ContactPerson).HasMaxLength(150);
        builder.Property(x => x.Mobile).HasMaxLength(20).IsRequired();
        builder.Property(x => x.AlternateMobile).HasMaxLength(20);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.GstNumber).HasMaxLength(30);
        builder.Property(x => x.SuppliedCategories).HasMaxLength(300);
        builder.Property(x => x.PaymentTerms).HasMaxLength(200);
        builder.Property(x => x.OutstandingBalance).HasPrecision(18, 2);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class InventoryTransactionConfiguration : IEntityTypeConfiguration<InventoryTransaction>
{
    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.ToTable("InventoryTransactions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UnitCost).HasPrecision(18, 2);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => x.IngredientId);
        builder.HasIndex(x => x.TransactionAtUtc);

        builder.HasOne(x => x.Ingredient).WithMany().HasForeignKey(x => x.IngredientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class OrderExpenseConfiguration : IEntityTypeConfiguration<OrderExpense>
{
    public void Configure(EntityTypeBuilder<OrderExpense> builder)
    {
        builder.ToTable("OrderExpenses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Description).HasMaxLength(300).IsRequired();
        builder.Property(x => x.EstimatedAmount).HasPrecision(18, 2);
        builder.Property(x => x.ActualAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaidBy).HasMaxLength(150);
        builder.Property(x => x.ReceiptAttachmentUrl).HasMaxLength(500);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => x.OrderId);
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(1000).IsRequired();

        builder.HasIndex(x => new { x.UserId, x.IsRead });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CustomerFeedbackConfiguration : IEntityTypeConfiguration<CustomerFeedback>
{
    public void Configure(EntityTypeBuilder<CustomerFeedback> builder)
    {
        builder.ToTable("CustomerFeedback");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Comments).HasMaxLength(1000);
        builder.HasIndex(x => x.OrderId).IsUnique();

        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class BusinessSettingConfiguration : IEntityTypeConfiguration<BusinessSetting>
{
    public void Configure(EntityTypeBuilder<BusinessSetting> builder)
    {
        builder.ToTable("BusinessSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Key).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Value).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300);
        builder.HasIndex(x => x.Key).IsUnique();
    }
}
