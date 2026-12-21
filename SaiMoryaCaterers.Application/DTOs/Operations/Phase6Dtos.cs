using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Application.DTOs.Operations;

// --- Workforce ---
public sealed record EmployeeOptionDto(
    Guid EmployeeProfileId,
    Guid UserId,
    string EmployeeCode,
    string FullName,
    EmployeeSkillCategory SkillCategory,
    decimal DefaultDailyRate,
    decimal DefaultOvertimeRate);

public sealed record CreateAssignmentRequest(
    Guid OrderId,
    Guid EmployeeId,
    string RoleForEvent,
    DateOnly WorkDate,
    TimeOnly? ReportingTime,
    TimeOnly? ExpectedEndTime,
    string AssignedLocation,
    decimal? DailyRateOverride,
    decimal? OvertimeRateOverride,
    decimal TravelAllowance,
    decimal AdditionalAllowance,
    string? Remarks);

public sealed record AssignmentDto(
    Guid Id,
    Guid OrderId,
    string OrderNumber,
    string FunctionName,
    Guid EmployeeId,
    string EmployeeName,
    string RoleForEvent,
    DateOnly WorkDate,
    TimeOnly? ReportingTime,
    TimeOnly? ExpectedEndTime,
    string AssignedLocation,
    decimal DailyRate,
    decimal OvertimeRate,
    decimal TravelAllowance,
    decimal AdditionalAllowance,
    decimal TotalEstimatedPayment,
    AssignmentStatus AssignmentStatus,
    AttendanceStatus AttendanceStatus,
    bool HasOverlapWarning);

public sealed record RecordAttendanceRequest(
    Guid EmployeeId,
    Guid OrderId,
    DateOnly WorkDate,
    decimal TotalWorkingHours,
    bool IsHalfDay,
    decimal OvertimeHours,
    AttendanceStatus AttendanceStatus,
    string? Remarks);

public sealed record AttendanceDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    Guid OrderId,
    string OrderNumber,
    DateOnly WorkDate,
    decimal TotalWorkingHours,
    bool IsHalfDay,
    decimal OvertimeHours,
    AttendanceStatus AttendanceStatus,
    string? Remarks);

// --- Payments ---
public sealed record RecordCustomerPaymentRequest(
    Guid OrderId,
    PaymentType PaymentType,
    decimal Amount,
    PaymentMethodType PaymentMethod,
    string? TransactionReference,
    string? ChequeNumber,
    string? BankName,
    TransactionStatus TransactionStatus,
    string? Remarks);

public sealed record CustomerPaymentDto(
    Guid Id,
    string PaymentReferenceNumber,
    Guid OrderId,
    string OrderNumber,
    string CustomerName,
    DateTime PaymentDateUtc,
    PaymentType PaymentType,
    decimal Amount,
    PaymentMethodType PaymentMethod,
    string? TransactionReference,
    TransactionStatus TransactionStatus,
    string? Remarks);

public sealed record OrderPaymentSummaryDto(
    Guid OrderId,
    string OrderNumber,
    decimal TotalAmount,
    decimal TotalConfirmedPaid,
    decimal TotalRefunded,
    decimal RemainingBalance,
    decimal CompletionPercentage,
    OrderPaymentStatus PaymentStatus,
    IReadOnlyList<CustomerPaymentDto> Payments);

public sealed record RecordEmployeePaymentRequest(
    Guid EmployeeOrManagerUserId,
    Guid? RelatedOrderId,
    string? SalaryPeriod,
    decimal BasicAmount,
    decimal OvertimeAmount,
    decimal Allowances,
    decimal Bonus,
    decimal Deductions,
    decimal AdvanceAdjustment,
    decimal PaidAmount,
    PaymentMethodType PaymentMethod,
    string? TransactionReference,
    string? Remarks);

public sealed record EmployeePaymentDto(
    Guid Id,
    string PaymentReferenceNumber,
    Guid EmployeeOrManagerUserId,
    string RecipientName,
    string? OrderNumber,
    string? SalaryPeriod,
    DateTime PaymentDateUtc,
    decimal NetPayableAmount,
    decimal PaidAmount,
    decimal PendingAmount,
    PaymentMethodType PaymentMethod,
    TransactionStatus TransactionStatus,
    string? Remarks);

// --- Suppliers, Inventory & Expenses ---
public sealed record SaveSupplierRequest(
    string Name,
    string? CompanyName,
    string? ContactPerson,
    string Mobile,
    string? Email,
    string? Address,
    string? GstNumber,
    string? SuppliedCategories,
    string? PaymentTerms,
    bool IsActive);

public sealed record SupplierDto(
    Guid Id,
    string Name,
    string? CompanyName,
    string? ContactPerson,
    string Mobile,
    string? Email,
    string? GstNumber,
    string? SuppliedCategories,
    decimal OutstandingBalance,
    bool IsActive);

public sealed record RecordInventoryTransactionRequest(
    Guid IngredientId,
    Guid? OrderId,
    Guid? SupplierId,
    InventoryTransactionType TransactionType,
    decimal Quantity,
    MeasurementUnitType Unit,
    decimal UnitCost,
    DateOnly? PurchaseDate,
    DateOnly? ExpiryDate,
    string? Remarks);

public sealed record InventoryTransactionDto(
    Guid Id,
    string IngredientName,
    string? OrderNumber,
    string? SupplierName,
    InventoryTransactionType TransactionType,
    decimal Quantity,
    MeasurementUnitType Unit,
    decimal UnitCost,
    DateTime TransactionAtUtc,
    string? Remarks);

public sealed record CreateOrderExpenseRequest(
    Guid OrderId,
    ExpenseCategory Category,
    string Description,
    DateOnly ExpenseDate,
    decimal EstimatedAmount,
    decimal ActualAmount,
    PaymentMethodType PaymentMethod,
    string? PaidBy,
    string? Remarks);

public sealed record OrderExpenseDto(
    Guid Id,
    ExpenseCategory Category,
    string Description,
    DateOnly ExpenseDate,
    decimal EstimatedAmount,
    decimal ActualAmount,
    PaymentMethodType PaymentMethod,
    string? PaidBy,
    string? Remarks);

public sealed record OrderProfitSummaryDto(
    Guid OrderId,
    string OrderNumber,
    decimal TotalRevenue,
    decimal TotalEstimatedExpenses,
    decimal TotalActualExpenses,
    decimal EstimatedProfit,
    decimal ActualProfit,
    decimal ProfitPercentage,
    IReadOnlyList<OrderExpenseDto> Expenses);

// --- Notifications & Feedback ---
public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Message,
    Guid? ReferenceId,
    bool IsRead,
    DateTime CreatedAtUtc);

public sealed record SubmitFeedbackRequest(
    Guid OrderId,
    int Rating,
    int FoodQualityRating,
    int ServiceRating,
    string? Comments);

// --- Dashboards & Reports ---
public sealed record MonthlyChartPointDto(string Month, int BookingsCount, decimal Revenue);

public sealed record DashboardSummaryDto(
    string Role,
    IReadOnlyDictionary<string, decimal> Metrics,
    IReadOnlyList<MonthlyChartPointDto> MonthlyChart);

public sealed record BusinessReportRowDto(
    string OrderNumber,
    string FunctionName,
    string CustomerName,
    DateOnly FunctionDate,
    OrderStatus OrderStatus,
    OrderPaymentStatus PaymentStatus,
    decimal Revenue,
    decimal ActualExpenses,
    decimal Profit);

public sealed record BusinessReportDto(
    DateOnly FromDate,
    DateOnly ToDate,
    int TotalOrders,
    decimal TotalRevenue,
    decimal TotalExpenses,
    decimal NetProfit,
    IReadOnlyList<BusinessReportRowDto> Rows);

public sealed record BusinessSettingDto(string Key, string Value, string? Description);

public sealed record SaveBusinessSettingsRequest(IReadOnlyList<BusinessSettingDto> Settings);
