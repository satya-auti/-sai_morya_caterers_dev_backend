using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Operations;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class OperationsController : ControllerBase
{
    private readonly IOperationsService _service;
    private readonly ICurrentUserService _currentUserService;

    public OperationsController(IOperationsService service, ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet("suppliers")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SupplierDto>>>> GetSuppliers(CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyList<SupplierDto>>.Ok(await _service.GetSuppliersAsync(cancellationToken)));

    [HttpPost("suppliers")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> CreateSupplier(
        [FromBody] SaveSupplierRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponse<SupplierDto>.Ok(await _service.CreateSupplierAsync(request, cancellationToken), "Supplier saved."));

    [HttpGet("inventory")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryTransactionDto>>>> GetInventory(CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyList<InventoryTransactionDto>>.Ok(await _service.GetInventoryTransactionsAsync(cancellationToken)));

    [HttpPost("inventory")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<InventoryTransactionDto>>> RecordInventory(
        [FromBody] RecordInventoryTransactionRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponse<InventoryTransactionDto>.Ok(await _service.RecordInventoryTransactionAsync(request, cancellationToken), "Inventory updated."));

    [HttpGet("expenses/order/{orderId:guid}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<OrderProfitSummaryDto>>> GetOrderProfit(Guid orderId, CancellationToken cancellationToken)
        => Ok(ApiResponse<OrderProfitSummaryDto>.Ok(await _service.GetOrderProfitSummaryAsync(orderId, cancellationToken)));

    [HttpPost("expenses")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<OrderExpenseDto>>> AddExpense(
        [FromBody] CreateOrderExpenseRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponse<OrderExpenseDto>.Ok(await _service.AddOrderExpenseAsync(request, cancellationToken), "Expense recorded."));

    [HttpGet("notifications")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NotificationDto>>>> GetNotifications(CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        return Ok(ApiResponse<IReadOnlyList<NotificationDto>>.Ok(await _service.GetNotificationsAsync(userId, cancellationToken)));
    }

    [HttpPatch("notifications/{id:guid}/read")]
    public async Task<ActionResult<ApiResponse<object>>> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        await _service.MarkNotificationReadAsync(id, userId, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }));
    }

    [HttpPost("feedback")]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<ApiResponse<object>>> SubmitFeedback(
        [FromBody] SubmitFeedbackRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        await _service.SubmitFeedbackAsync(userId, request, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }, "Thank you for your feedback!"));
    }

    [HttpGet("settings")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BusinessSettingDto>>>> GetSettings(CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyList<BusinessSettingDto>>.Ok(await _service.GetBusinessSettingsAsync(cancellationToken)));

    [HttpPut("settings")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BusinessSettingDto>>>> SaveSettings(
        [FromBody] SaveBusinessSettingsRequest request,
        CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyList<BusinessSettingDto>>.Ok(await _service.SaveBusinessSettingsAsync(request, cancellationToken), "Business settings saved."));
}
