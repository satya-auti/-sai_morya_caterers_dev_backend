using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Operations;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class WorkforceService : IWorkforceService
{
    private readonly IApplicationDbContext _dbContext;

    public WorkforceService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<EmployeeOptionDto>> GetEmployeesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.EmployeeProfiles
            .Include(e => e.User)
            .AsNoTracking()
            .Where(e => e.User.Status == AccountStatus.Active)
            .OrderBy(e => e.User.FullName)
            .Select(e => new EmployeeOptionDto(
                e.Id,
                e.UserId,
                e.EmployeeCode,
                e.User.FullName,
                e.SkillCategory,
                e.DefaultDailyRate,
                e.DefaultOvertimeRate))
            .ToListAsync(cancellationToken);
    }

    public async Task<AssignmentDto> AssignEmployeeAsync(CreateAssignmentRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        var employee = await _dbContext.EmployeeProfiles
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeProfile), request.EmployeeId);

        var hasOverlap = await _dbContext.EmployeeAssignments.AnyAsync(a =>
            a.EmployeeId == request.EmployeeId &&
            a.WorkDate == request.WorkDate &&
            a.OrderId != request.OrderId &&
            a.AssignmentStatus != AssignmentStatus.Cancelled,
            cancellationToken);

        var dailyRate = request.DailyRateOverride ?? employee.DefaultDailyRate;
        var overtimeRate = request.OvertimeRateOverride ?? employee.DefaultOvertimeRate;
        var totalEstimated = dailyRate + request.TravelAllowance + request.AdditionalAllowance;

        var assignment = new EmployeeAssignment
        {
            OrderId = order.Id,
            EmployeeId = employee.Id,
            RoleForEvent = request.RoleForEvent.Trim(),
            WorkDate = request.WorkDate,
            ReportingTime = request.ReportingTime,
            ExpectedEndTime = request.ExpectedEndTime,
            AssignedLocation = request.AssignedLocation.Trim(),
            DailyRate = dailyRate,
            OvertimeRate = overtimeRate,
            TravelAllowance = request.TravelAllowance,
            AdditionalAllowance = request.AdditionalAllowance,
            TotalEstimatedPayment = totalEstimated,
            Remarks = request.Remarks?.Trim()
        };

        await _dbContext.EmployeeAssignments.AddAsync(assignment, cancellationToken);
        await _dbContext.Notifications.AddAsync(new Notification
        {
            UserId = employee.UserId,
            Type = NotificationType.EmployeeAssigned,
            Title = "New Event Assignment",
            Message = $"You are assigned to {order.FunctionName} ({order.OrderNumber}) on {request.WorkDate:dd-MMM-yyyy} as {request.RoleForEvent}.",
            ReferenceId = order.Id
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AssignmentDto(
            assignment.Id,
            order.Id,
            order.OrderNumber,
            order.FunctionName,
            employee.Id,
            employee.User.FullName,
            assignment.RoleForEvent,
            assignment.WorkDate,
            assignment.ReportingTime,
            assignment.ExpectedEndTime,
            assignment.AssignedLocation,
            assignment.DailyRate,
            assignment.OvertimeRate,
            assignment.TravelAllowance,
            assignment.AdditionalAllowance,
            assignment.TotalEstimatedPayment,
            assignment.AssignmentStatus,
            assignment.AttendanceStatus,
            hasOverlap);
    }

    public async Task<IReadOnlyList<AssignmentDto>> GetAssignmentsAsync(
        Guid? orderId,
        Guid currentUserId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.EmployeeAssignments
            .Include(a => a.Order)
            .Include(a => a.Employee).ThenInclude(e => e.User)
            .AsNoTracking()
            .AsQueryable();

        if (!isStaff)
        {
            query = query.Where(a => a.Employee.UserId == currentUserId);
        }

        if (orderId.HasValue)
        {
            query = query.Where(a => a.OrderId == orderId.Value);
        }

        return await query
            .OrderByDescending(a => a.WorkDate)
            .Select(a => new AssignmentDto(
                a.Id,
                a.OrderId,
                a.Order.OrderNumber,
                a.Order.FunctionName,
                a.EmployeeId,
                a.Employee.User.FullName,
                a.RoleForEvent,
                a.WorkDate,
                a.ReportingTime,
                a.ExpectedEndTime,
                a.AssignedLocation,
                a.DailyRate,
                a.OvertimeRate,
                a.TravelAllowance,
                a.AdditionalAllowance,
                a.TotalEstimatedPayment,
                a.AssignmentStatus,
                a.AttendanceStatus,
                false))
            .ToListAsync(cancellationToken);
    }

    public async Task<AttendanceDto> RecordAttendanceAsync(
        RecordAttendanceRequest request,
        Guid staffUserId,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);
        var emp = await _dbContext.EmployeeProfiles.Include(e => e.User).FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeProfile), request.EmployeeId);

        var attendance = await _dbContext.EmployeeAttendances
            .FirstOrDefaultAsync(a => a.EmployeeId == request.EmployeeId && a.OrderId == request.OrderId && a.WorkDate == request.WorkDate, cancellationToken);

        if (attendance is null)
        {
            attendance = new EmployeeAttendance
            {
                EmployeeId = request.EmployeeId,
                OrderId = request.OrderId,
                WorkDate = request.WorkDate
            };
            await _dbContext.EmployeeAttendances.AddAsync(attendance, cancellationToken);
        }

        attendance.TotalWorkingHours = request.TotalWorkingHours;
        attendance.IsHalfDay = request.IsHalfDay;
        attendance.OvertimeHours = request.OvertimeHours;
        attendance.AttendanceStatus = request.AttendanceStatus;
        attendance.ApprovedByUserId = staffUserId;
        attendance.Remarks = request.Remarks?.Trim();

        var assignment = await _dbContext.EmployeeAssignments
            .FirstOrDefaultAsync(a => a.EmployeeId == request.EmployeeId && a.OrderId == request.OrderId && a.WorkDate == request.WorkDate, cancellationToken);
        if (assignment is not null)
        {
            assignment.AttendanceStatus = request.AttendanceStatus;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AttendanceDto(
            attendance.Id,
            emp.Id,
            emp.User.FullName,
            order.Id,
            order.OrderNumber,
            attendance.WorkDate,
            attendance.TotalWorkingHours,
            attendance.IsHalfDay,
            attendance.OvertimeHours,
            attendance.AttendanceStatus,
            attendance.Remarks);
    }

    public async Task<IReadOnlyList<AttendanceDto>> GetAttendanceAsync(
        Guid? orderId,
        Guid currentUserId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.EmployeeAttendances
            .Include(a => a.Employee).ThenInclude(e => e.User)
            .Include(a => a.Order)
            .AsNoTracking()
            .AsQueryable();

        if (!isStaff)
        {
            query = query.Where(a => a.Employee.UserId == currentUserId);
        }

        if (orderId.HasValue)
        {
            query = query.Where(a => a.OrderId == orderId.Value);
        }

        return await query
            .OrderByDescending(a => a.WorkDate)
            .Select(a => new AttendanceDto(
                a.Id,
                a.EmployeeId,
                a.Employee.User.FullName,
                a.OrderId,
                a.Order.OrderNumber,
                a.WorkDate,
                a.TotalWorkingHours,
                a.IsHalfDay,
                a.OvertimeHours,
                a.AttendanceStatus,
                a.Remarks))
            .ToListAsync(cancellationToken);
    }
}
