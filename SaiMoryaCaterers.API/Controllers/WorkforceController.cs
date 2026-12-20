using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Operations;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class WorkforceController : ControllerBase
{
    private readonly IWorkforceService _service;
    private readonly ICurrentUserService _currentUserService;

    public WorkforceController(IWorkforceService service, ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet("employees")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EmployeeOptionDto>>>> GetEmployees(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<EmployeeOptionDto>>.Ok(await _service.GetEmployeesAsync(cancellationToken)));
    }

    [HttpGet("assignments")]
    [Authorize(Roles = "Admin,Manager,Employee")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AssignmentDto>>>> GetAssignments(
        [FromQuery] Guid? orderId,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        return Ok(ApiResponse<IReadOnlyList<AssignmentDto>>.Ok(await _service.GetAssignmentsAsync(orderId, userId, isStaff, cancellationToken)));
    }

    [HttpPost("assignments")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<AssignmentDto>>> Assign(
        [FromBody] CreateAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _service.AssignEmployeeAsync(request, cancellationToken);
        var msg = created.HasOverlapWarning
            ? "Employee assigned, but has an overlapping assignment on this date."
            : "Employee assigned successfully.";
        return Ok(ApiResponse<AssignmentDto>.Ok(created, msg));
    }

    [HttpGet("attendance")]
    [Authorize(Roles = "Admin,Manager,Employee")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AttendanceDto>>>> GetAttendance(
        [FromQuery] Guid? orderId,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        return Ok(ApiResponse<IReadOnlyList<AttendanceDto>>.Ok(await _service.GetAttendanceAsync(orderId, userId, isStaff, cancellationToken)));
    }

    [HttpPost("attendance")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<AttendanceDto>>> RecordAttendance(
        [FromBody] RecordAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        var staffId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        return Ok(ApiResponse<AttendanceDto>.Ok(await _service.RecordAttendanceAsync(request, staffId, cancellationToken), "Attendance recorded."));
    }
}
