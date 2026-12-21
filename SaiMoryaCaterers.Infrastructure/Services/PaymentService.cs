using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Operations;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class PaymentService : IPaymentService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeService _dateTimeService;

    public PaymentService(IApplicationDbContext dbContext, IDateTimeService dateTimeService)
    {
        _dbContext = dbContext;
        _dateTimeService = dateTimeService;
    }

    public async Task<OrderPaymentSummaryDto> GetOrderPaymentsAsync(
        Guid orderId,
        Guid currentUserId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Customer).ThenInclude(c => c.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (!isStaff && order.Customer.UserId != currentUserId)
        {
            throw new UnauthorizedAccessException("You cannot access another customer's payment records.");
        }

        var payments = await _dbContext.CustomerPayments
            .AsNoTracking()
            .Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.PaymentDateUtc)
            .Select(p => new CustomerPaymentDto(
                p.Id,
                p.PaymentReferenceNumber,
                p.OrderId,
                order.OrderNumber,
                order.Customer.User.FullName,
                p.PaymentDateUtc,
                p.PaymentType,
                p.Amount,
                p.PaymentMethod,
                p.TransactionReference,
                p.TransactionStatus,
                p.Remarks))
            .ToListAsync(cancellationToken);

        var confirmedPaid = payments
            .Where(p => p.TransactionStatus == TransactionStatus.Confirmed && p.PaymentType != PaymentType.Refund)
            .Sum(p => p.Amount);
        var totalRefunded = payments
            .Where(p => p.TransactionStatus == TransactionStatus.Confirmed && p.PaymentType == PaymentType.Refund)
            .Sum(p => p.Amount);

        var netPaid = confirmedPaid - totalRefunded;
        var remaining = Math.Max(0m, order.TotalAmount - netPaid);
        var pct = order.TotalAmount <= 0 ? 0m : Math.Min(100m, Math.Round((netPaid / order.TotalAmount) * 100m, 2));

        return new OrderPaymentSummaryDto(
            order.Id,
            order.OrderNumber,
            order.TotalAmount,
            confirmedPaid,
            totalRefunded,
            remaining,
            pct,
            order.PaymentStatus,
            payments);
    }

    public async Task<CustomerPaymentDto> GetCustomerPaymentByIdAsync(
        Guid paymentId,
        Guid currentUserId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var p = await _dbContext.CustomerPayments
            .Include(x => x.Order)
            .Include(x => x.Customer).ThenInclude(c => c.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == paymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerPayment), paymentId);

        if (!isStaff && p.Customer.UserId != currentUserId)
        {
            throw new UnauthorizedAccessException("You cannot access another customer's receipt.");
        }

        return new CustomerPaymentDto(
            p.Id,
            p.PaymentReferenceNumber,
            p.OrderId,
            p.Order.OrderNumber,
            p.Customer.User.FullName,
            p.PaymentDateUtc,
            p.PaymentType,
            p.Amount,
            p.PaymentMethod,
            p.TransactionReference,
            p.TransactionStatus,
            p.Remarks);
    }

    public async Task<CustomerPaymentDto> RecordCustomerPaymentAsync(
        RecordCustomerPaymentRequest request,
        Guid staffUserId,
        CancellationToken cancellationToken = default)
    {
        if (request.Amount <= 0)
        {
            throw new BusinessRuleException("Payment amount must be greater than zero.");
        }

        var order = await _dbContext.Orders
            .Include(o => o.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        var now = _dateTimeService.UtcNow;
        var count = await _dbContext.CustomerPayments.CountAsync(cancellationToken) + 1;
        var refNo = $"SMC-PAY-{_dateTimeService.IstNow.Year}-{count:D4}";

        var payment = new CustomerPayment
        {
            PaymentReferenceNumber = refNo,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            PaymentDateUtc = now,
            PaymentType = request.PaymentType,
            Amount = request.Amount,
            PaymentMethod = request.PaymentMethod,
            TransactionReference = request.TransactionReference?.Trim(),
            ChequeNumber = request.ChequeNumber?.Trim(),
            BankName = request.BankName?.Trim(),
            TransactionStatus = request.TransactionStatus,
            ReceivedByUserId = staffUserId,
            Remarks = request.Remarks?.Trim()
        };

        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);
        await _dbContext.CustomerPayments.AddAsync(payment, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await RecalculateOrderPaymentStatusAsync(order, cancellationToken);

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            UserId = staffUserId,
            Action = "RecordCustomerPayment",
            EntityName = nameof(CustomerPayment),
            EntityId = payment.Id.ToString(),
            NewValuesJson = $"{{\"ref\":\"{refNo}\",\"amount\":{request.Amount},\"status\":\"{request.TransactionStatus}\"}}",
            CreatedAtUtc = now
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new CustomerPaymentDto(
            payment.Id,
            payment.PaymentReferenceNumber,
            order.Id,
            order.OrderNumber,
            order.Customer.User.FullName,
            payment.PaymentDateUtc,
            payment.PaymentType,
            payment.Amount,
            payment.PaymentMethod,
            payment.TransactionReference,
            payment.TransactionStatus,
            payment.Remarks);
    }

    public async Task<CustomerPaymentDto> ReverseCustomerPaymentAsync(
        Guid paymentId,
        Guid adminUserId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var original = await _dbContext.CustomerPayments
            .Include(p => p.Order).ThenInclude(o => o.Customer).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerPayment), paymentId);

        if (original.TransactionStatus == TransactionStatus.Reversed)
        {
            throw new BusinessRuleException("This payment has already been reversed.");
        }

        var now = _dateTimeService.UtcNow;
        original.TransactionStatus = TransactionStatus.Reversed;
        original.Remarks = $"{original.Remarks} [REVERSED: {reason}]".Trim();

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            UserId = adminUserId,
            Action = "ReverseCustomerPayment",
            EntityName = nameof(CustomerPayment),
            EntityId = original.Id.ToString(),
            OldValuesJson = $"{{\"status\":\"Confirmed\",\"amount\":{original.Amount}}}",
            NewValuesJson = $"{{\"status\":\"Reversed\",\"reason\":\"{reason}\"}}",
            CreatedAtUtc = now
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await RecalculateOrderPaymentStatusAsync(original.Order, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CustomerPaymentDto(
            original.Id,
            original.PaymentReferenceNumber,
            original.OrderId,
            original.Order.OrderNumber,
            original.Order.Customer.User.FullName,
            original.PaymentDateUtc,
            original.PaymentType,
            original.Amount,
            original.PaymentMethod,
            original.TransactionReference,
            original.TransactionStatus,
            original.Remarks);
    }

    public async Task<IReadOnlyList<EmployeePaymentDto>> GetEmployeePaymentsAsync(
        Guid currentUserId,
        bool isAdminOrManager,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.EmployeePayments
            .Include(p => p.EmployeeOrManagerUser)
            .Include(p => p.RelatedOrder)
            .AsNoTracking()
            .AsQueryable();

        if (!isAdminOrManager)
        {
            query = query.Where(p => p.EmployeeOrManagerUserId == currentUserId);
        }

        return await query
            .OrderByDescending(p => p.PaymentDateUtc)
            .Select(p => new EmployeePaymentDto(
                p.Id,
                p.PaymentReferenceNumber,
                p.EmployeeOrManagerUserId,
                p.EmployeeOrManagerUser.FullName,
                p.RelatedOrder != null ? p.RelatedOrder.OrderNumber : null,
                p.SalaryPeriod,
                p.PaymentDateUtc,
                p.NetPayableAmount,
                p.PaidAmount,
                p.PendingAmount,
                p.PaymentMethod,
                p.TransactionStatus,
                p.Remarks))
            .ToListAsync(cancellationToken);
    }

    public async Task<EmployeePaymentDto> GetEmployeePaymentByIdAsync(
        Guid paymentId,
        Guid currentUserId,
        bool isAdminOrManager,
        CancellationToken cancellationToken = default)
    {
        var p = await _dbContext.EmployeePayments
            .Include(x => x.EmployeeOrManagerUser)
            .Include(x => x.RelatedOrder)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == paymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeePayment), paymentId);

        if (!isAdminOrManager && p.EmployeeOrManagerUserId != currentUserId)
        {
            throw new UnauthorizedAccessException("You cannot access another employee's payment receipt.");
        }

        return new EmployeePaymentDto(
            p.Id,
            p.PaymentReferenceNumber,
            p.EmployeeOrManagerUserId,
            p.EmployeeOrManagerUser.FullName,
            p.RelatedOrder?.OrderNumber,
            p.SalaryPeriod,
            p.PaymentDateUtc,
            p.NetPayableAmount,
            p.PaidAmount,
            p.PendingAmount,
            p.PaymentMethod,
            p.TransactionStatus,
            p.Remarks);
    }

    public async Task<EmployeePaymentDto> RecordEmployeePaymentAsync(
        RecordEmployeePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var recipient = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.EmployeeOrManagerUserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.EmployeeOrManagerUserId);

        var netPayable = Math.Max(0m,
            request.BasicAmount + request.OvertimeAmount + request.Allowances + request.Bonus - request.Deductions - request.AdvanceAdjustment);
        var pending = Math.Max(0m, netPayable - request.PaidAmount);

        var now = _dateTimeService.UtcNow;
        var count = await _dbContext.EmployeePayments.CountAsync(cancellationToken) + 1;
        var refNo = $"SMC-EMPPAY-{_dateTimeService.IstNow.Year}-{count:D4}";

        var payment = new EmployeePayment
        {
            PaymentReferenceNumber = refNo,
            EmployeeOrManagerUserId = request.EmployeeOrManagerUserId,
            RelatedOrderId = request.RelatedOrderId,
            SalaryPeriod = request.SalaryPeriod?.Trim(),
            PaymentDateUtc = now,
            BasicAmount = request.BasicAmount,
            OvertimeAmount = request.OvertimeAmount,
            Allowances = request.Allowances,
            Bonus = request.Bonus,
            Deductions = request.Deductions,
            AdvanceAdjustment = request.AdvanceAdjustment,
            NetPayableAmount = netPayable,
            PaidAmount = request.PaidAmount,
            PendingAmount = pending,
            PaymentMethod = request.PaymentMethod,
            TransactionReference = request.TransactionReference?.Trim(),
            TransactionStatus = TransactionStatus.Confirmed,
            Remarks = request.Remarks?.Trim()
        };

        await _dbContext.EmployeePayments.AddAsync(payment, cancellationToken);
        await _dbContext.Notifications.AddAsync(new Notification
        {
            UserId = recipient.Id,
            Type = NotificationType.EmployeePaymentCompleted,
            Title = "Payment Recorded",
            Message = $"Payment {refNo} of ₹{request.PaidAmount:N2} has been processed.",
            ReferenceId = payment.Id
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new EmployeePaymentDto(
            payment.Id,
            payment.PaymentReferenceNumber,
            recipient.Id,
            recipient.FullName,
            null,
            payment.SalaryPeriod,
            payment.PaymentDateUtc,
            payment.NetPayableAmount,
            payment.PaidAmount,
            payment.PendingAmount,
            payment.PaymentMethod,
            payment.TransactionStatus,
            payment.Remarks);
    }

    private async Task RecalculateOrderPaymentStatusAsync(Order order, CancellationToken cancellationToken)
    {
        var confirmedPayments = await _dbContext.CustomerPayments
            .Where(p => p.OrderId == order.Id && p.TransactionStatus == TransactionStatus.Confirmed)
            .ToListAsync(cancellationToken);

        var paid = confirmedPayments.Where(p => p.PaymentType != PaymentType.Refund).Sum(p => p.Amount);
        var refunded = confirmedPayments.Where(p => p.PaymentType == PaymentType.Refund).Sum(p => p.Amount);
        var net = paid - refunded;

        if (refunded > 0 && net <= 0)
        {
            order.PaymentStatus = OrderPaymentStatus.Refunded;
        }
        else if (net <= 0)
        {
            order.PaymentStatus = OrderPaymentStatus.Unpaid;
        }
        else if (net < order.TotalAmount)
        {
            order.PaymentStatus = OrderPaymentStatus.PartiallyPaid;
        }
        else if (net == order.TotalAmount)
        {
            order.PaymentStatus = OrderPaymentStatus.FullyPaid;
        }
        else
        {
            order.PaymentStatus = OrderPaymentStatus.Overpaid;
        }
    }
}
