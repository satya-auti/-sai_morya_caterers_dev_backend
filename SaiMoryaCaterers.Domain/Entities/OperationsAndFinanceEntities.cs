using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Domain.Entities;

public class EmployeeAssignment : AuditableEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid EmployeeId { get; set; }
    public EmployeeProfile Employee { get; set; } = null!;

    public string RoleForEvent { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public TimeOnly? ReportingTime { get; set; }
    public TimeOnly? ExpectedEndTime { get; set; }
    public string AssignedLocation { get; set; } = string.Empty;

    public decimal DailyRate { get; set; }
    public decimal OvertimeRate { get; set; }
    public decimal TravelAllowance { get; set; }
    public decimal AdditionalAllowance { get; set; }
    public decimal TotalEstimatedPayment { get; set; }

    public AssignmentStatus AssignmentStatus { get; set; } = AssignmentStatus.Assigned;
    public AttendanceStatus AttendanceStatus { get; set; } = AttendanceStatus.Scheduled;
    public string? Remarks { get; set; }
}

public class EmployeeAttendance : AuditableEntity
{
    public Guid EmployeeId { get; set; }
    public EmployeeProfile Employee { get; set; } = null!;

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public DateOnly WorkDate { get; set; }
    public DateTime? CheckInTimeUtc { get; set; }
    public DateTime? CheckOutTimeUtc { get; set; }
    public decimal TotalWorkingHours { get; set; }
    public bool IsHalfDay { get; set; }
    public decimal OvertimeHours { get; set; }
    public AttendanceStatus AttendanceStatus { get; set; } = AttendanceStatus.PresentFullDay;
    public Guid? ApprovedByUserId { get; set; }
    public string? Remarks { get; set; }
}

public class CustomerPayment : AuditableEntity
{
    public string PaymentReferenceNumber { get; set; } = string.Empty;

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid CustomerId { get; set; }
    public CustomerProfile Customer { get; set; } = null!;

    public DateTime PaymentDateUtc { get; set; } = DateTime.UtcNow;
    public PaymentType PaymentType { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethodType PaymentMethod { get; set; }
    public string? TransactionReference { get; set; }
    public string? ChequeNumber { get; set; }
    public string? BankName { get; set; }
    public string? PaymentProofUrl { get; set; }
    public TransactionStatus TransactionStatus { get; set; } = TransactionStatus.Confirmed;
    public Guid? ReceivedByUserId { get; set; }
    public Guid? ReversedPaymentId { get; set; }
    public string? Remarks { get; set; }
}

public class EmployeePayment : AuditableEntity
{
    public string PaymentReferenceNumber { get; set; } = string.Empty;
    public Guid EmployeeOrManagerUserId { get; set; }
    public User EmployeeOrManagerUser { get; set; } = null!;

    public Guid? RelatedOrderId { get; set; }
    public Order? RelatedOrder { get; set; }

    public string? SalaryPeriod { get; set; }
    public DateTime PaymentDateUtc { get; set; } = DateTime.UtcNow;

    public decimal BasicAmount { get; set; }
    public decimal OvertimeAmount { get; set; }
    public decimal Allowances { get; set; }
    public decimal Bonus { get; set; }
    public decimal Deductions { get; set; }
    public decimal AdvanceAdjustment { get; set; }
    public decimal NetPayableAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal PendingAmount { get; set; }

    public PaymentMethodType PaymentMethod { get; set; }
    public string? TransactionReference { get; set; }
    public TransactionStatus TransactionStatus { get; set; } = TransactionStatus.Confirmed;
    public string? Remarks { get; set; }
}

public class Supplier : SoftDeletableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? ContactPerson { get; set; }
    public string Mobile { get; set; } = string.Empty;
    public string? AlternateMobile { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? GstNumber { get; set; }
    public string? SuppliedCategories { get; set; }
    public string? PaymentTerms { get; set; }
    public decimal OutstandingBalance { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Remarks { get; set; }
}

public class InventoryTransaction : AuditableEntity
{
    public Guid IngredientId { get; set; }
    public Ingredient Ingredient { get; set; } = null!;

    public Guid? OrderId { get; set; }
    public Order? Order { get; set; }

    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public InventoryTransactionType TransactionType { get; set; }
    public decimal Quantity { get; set; }
    public MeasurementUnitType Unit { get; set; }
    public decimal UnitCost { get; set; }
    public DateOnly? PurchaseDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? Remarks { get; set; }
    public DateTime TransactionAtUtc { get; set; } = DateTime.UtcNow;
}

public class OrderExpense : AuditableEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public ExpenseCategory Category { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateOnly ExpenseDate { get; set; }
    public decimal EstimatedAmount { get; set; }
    public decimal ActualAmount { get; set; }
    public PaymentMethodType PaymentMethod { get; set; }
    public string? ReceiptAttachmentUrl { get; set; }
    public string? PaidBy { get; set; }
    public bool IsApproved { get; set; } = true;
    public string? Remarks { get; set; }
}

public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Guid? ReferenceId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class CustomerFeedback : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid CustomerId { get; set; }
    public CustomerProfile Customer { get; set; } = null!;

    public int Rating { get; set; }
    public int FoodQualityRating { get; set; }
    public int ServiceRating { get; set; }
    public string? Comments { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class BusinessSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
}
