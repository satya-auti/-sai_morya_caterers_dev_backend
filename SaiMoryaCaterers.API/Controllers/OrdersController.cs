using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Orders;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IPdfExportService _pdfService;
    private readonly ICurrentUserService _currentUserService;

    public OrdersController(
        IOrderService orderService,
        IPdfExportService pdfService,
        ICurrentUserService currentUserService)
    {
        _orderService = orderService;
        _pdfService = pdfService;
        _currentUserService = currentUserService;
    }

    [HttpGet("customers")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CustomerOptionDto>>>> GetCustomers(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<CustomerOptionDto>>.Ok(await _orderService.GetCustomerOptionsAsync(cancellationToken)));
    }

    [HttpPost]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> CreateManual(
        [FromBody] CreateManualOrderRequest request,
        CancellationToken cancellationToken)
    {
        var staffId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var created = await _orderService.CreateManualOrderAsync(request, staffId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<OrderDetailDto>.Ok(created, $"Order {created.OrderNumber} created."));
    }

    [HttpGet]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderListItemDto>>>> GetAll(
        [FromQuery] OrderQueryRequest query,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        var data = await _orderService.GetOrdersAsync(userId, isStaff, query, cancellationToken);
        return Ok(ApiResponse<PagedResult<OrderListItemDto>>.Ok(data));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        var detail = await _orderService.GetByIdAsync(id, userId, isStaff, cancellationToken);
        return Ok(ApiResponse<OrderDetailDto>.Ok(detail));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> UpdateStatus(
        Guid id,
        [FromBody] UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var staffId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var updated = await _orderService.UpdateOrderStatusAsync(id, staffId, request, cancellationToken);
        return Ok(ApiResponse<OrderDetailDto>.Ok(updated, "Order status updated."));
    }

    [HttpGet("{id:guid}/pdf")]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<IActionResult> DownloadPdf(Guid id, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        var detail = await _orderService.GetByIdAsync(id, userId, isStaff, cancellationToken);
        var bytes = _pdfService.GenerateOrderSummaryPdf(detail);
        return File(bytes, "application/pdf", $"{detail.OrderNumber}.pdf");
    }
}
