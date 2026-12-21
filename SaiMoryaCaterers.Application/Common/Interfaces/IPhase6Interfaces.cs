using SaiMoryaCaterers.Application.DTOs.Operations;

namespace SaiMoryaCaterers.Application.Common.Interfaces;

public interface IWorkforceService
{
    Task<IReadOnlyList<EmployeeOptionDto>> GetEmployeesAsync(CancellationToken cancellationToken = default);
    Task<AssignmentDto> AssignEmployeeAsync(CreateAssignmentRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssignmentDto>> GetAssignmentsAsync(Guid? orderId, Guid currentUserId, bool isStaff, CancellationToken cancellationToken = default);
    Task<AttendanceDto> RecordAttendanceAsync(RecordAttendanceRequest request, Guid staffUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceDto>> GetAttendanceAsync(Guid? orderId, Guid currentUserId, bool isStaff, CancellationToken cancellationToken = default);
}

public interface IPaymentService
{
    Task<OrderPaymentSummaryDto> GetOrderPaymentsAsync(Guid orderId, Guid currentUserId, bool isStaff, CancellationToken cancellationToken = default);
    Task<CustomerPaymentDto> GetCustomerPaymentByIdAsync(Guid paymentId, Guid currentUserId, bool isStaff, CancellationToken cancellationToken = default);
    Task<CustomerPaymentDto> RecordCustomerPaymentAsync(RecordCustomerPaymentRequest request, Guid staffUserId, CancellationToken cancellationToken = default);
    Task<CustomerPaymentDto> ReverseCustomerPaymentAsync(Guid paymentId, Guid adminUserId, string reason, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EmployeePaymentDto>> GetEmployeePaymentsAsync(Guid currentUserId, bool isAdminOrManager, CancellationToken cancellationToken = default);
    Task<EmployeePaymentDto> GetEmployeePaymentByIdAsync(Guid paymentId, Guid currentUserId, bool isAdminOrManager, CancellationToken cancellationToken = default);
    Task<EmployeePaymentDto> RecordEmployeePaymentAsync(RecordEmployeePaymentRequest request, CancellationToken cancellationToken = default);
}

public interface IOperationsService
{
    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken = default);
    Task<SupplierDto> CreateSupplierAsync(SaveSupplierRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryTransactionDto>> GetInventoryTransactionsAsync(CancellationToken cancellationToken = default);
    Task<InventoryTransactionDto> RecordInventoryTransactionAsync(RecordInventoryTransactionRequest request, CancellationToken cancellationToken = default);

    Task<OrderProfitSummaryDto> GetOrderProfitSummaryAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<OrderExpenseDto> AddOrderExpenseAsync(CreateOrderExpenseRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task MarkNotificationReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default);

    Task SubmitFeedbackAsync(Guid customerUserId, SubmitFeedbackRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BusinessSettingDto>> GetBusinessSettingsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BusinessSettingDto>> SaveBusinessSettingsAsync(SaveBusinessSettingsRequest request, CancellationToken cancellationToken = default);
}

public interface IDashboardAndReportService
{
    Task<DashboardSummaryDto> GetDashboardAsync(Guid currentUserId, string role, CancellationToken cancellationToken = default);
    Task<BusinessReportDto> GetBusinessReportAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);
    byte[] ExportBusinessReportExcel(BusinessReportDto report);
}
