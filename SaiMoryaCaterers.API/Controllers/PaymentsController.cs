using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Operations;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _service;
    private readonly ICurrentUserService _currentUserService;

    public PaymentsController(IPaymentService service, ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet("customer/order/{orderId:guid}")]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<ActionResult<ApiResponse<OrderPaymentSummaryDto>>> GetOrderPayments(Guid orderId, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        return Ok(ApiResponse<OrderPaymentSummaryDto>.Ok(await _service.GetOrderPaymentsAsync(orderId, userId, isStaff, cancellationToken)));
    }

    [HttpPost("customer")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<ApiResponse<CustomerPaymentDto>>> RecordCustomerPayment(
        [FromBody] RecordCustomerPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var staffId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        return Ok(ApiResponse<CustomerPaymentDto>.Ok(await _service.RecordCustomerPaymentAsync(request, staffId, cancellationToken), "Customer payment recorded."));
    }

    [HttpPost("customer/{paymentId:guid}/reverse")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<CustomerPaymentDto>>> ReverseCustomerPayment(
        Guid paymentId,
        [FromQuery] string reason,
        CancellationToken cancellationToken)
    {
        var adminId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        return Ok(ApiResponse<CustomerPaymentDto>.Ok(await _service.ReverseCustomerPaymentAsync(paymentId, adminId, reason, cancellationToken), "Payment reversed with audit trail."));
    }

    [HttpGet("employee")]
    [Authorize(Roles = "Admin,Manager,Employee")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EmployeePaymentDto>>>> GetEmployeePayments(CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isAdminOrManager = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        return Ok(ApiResponse<IReadOnlyList<EmployeePaymentDto>>.Ok(await _service.GetEmployeePaymentsAsync(userId, isAdminOrManager, cancellationToken)));
    }

    [HttpPost("employee")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<EmployeePaymentDto>>> RecordEmployeePayment(
        [FromBody] RecordEmployeePaymentRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<EmployeePaymentDto>.Ok(await _service.RecordEmployeePaymentAsync(request, cancellationToken), "Employee payment recorded."));
    }
}
