using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Orders;
using SaiMoryaCaterers.Application.DTOs.Quotations;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class QuotationsController : ControllerBase
{
    private readonly IQuotationService _quotationService;
    private readonly IPdfExportService _pdfService;
    private readonly ICurrentUserService _currentUserService;

    public QuotationsController(
        IQuotationService quotationService,
        IPdfExportService pdfService,
        ICurrentUserService currentUserService)
    {
        _quotationService = quotationService;
        _pdfService = pdfService;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<ApiResponse<QuotationDetailDto>>> Create(
        [FromBody] CreateQuotationRequest request,
        CancellationToken cancellationToken)
    {
        var staffId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var created = await _quotationService.CreateQuotationAsync(staffId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<QuotationDetailDto>.Ok(created, "Quotation created."));
    }

    [HttpGet]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<ActionResult<ApiResponse<PagedResult<QuotationListItemDto>>>> GetAll(
        [FromQuery] QuotationQueryRequest query,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        var data = await _quotationService.GetQuotationsAsync(userId, isStaff, query, cancellationToken);
        return Ok(ApiResponse<PagedResult<QuotationListItemDto>>.Ok(data));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<ActionResult<ApiResponse<QuotationDetailDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        var detail = await _quotationService.GetByIdAsync(id, userId, isStaff, cancellationToken);
        return Ok(ApiResponse<QuotationDetailDto>.Ok(detail));
    }

    [HttpPost("{id:guid}/send")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<ApiResponse<QuotationDetailDto>>> Send(Guid id, CancellationToken cancellationToken)
    {
        var updated = await _quotationService.SendQuotationAsync(id, cancellationToken);
        return Ok(ApiResponse<QuotationDetailDto>.Ok(updated, "Quotation sent to customer."));
    }

    [HttpPost("{id:guid}/respond")]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<ApiResponse<QuotationDetailDto>>> Respond(
        Guid id,
        [FromBody] CustomerQuotationActionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var updated = await _quotationService.RespondToQuotationAsync(id, userId, request, cancellationToken);
        return Ok(ApiResponse<QuotationDetailDto>.Ok(updated, "Response recorded."));
    }

    [HttpPost("{id:guid}/convert-to-order")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> ConvertToOrder(Guid id, CancellationToken cancellationToken)
    {
        var staffId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var order = await _quotationService.ConvertToOrderAsync(id, staffId, cancellationToken);
        return Ok(ApiResponse<OrderDetailDto>.Ok(order, $"Order {order.OrderNumber} created."));
    }

    [HttpGet("{id:guid}/pdf")]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<IActionResult> DownloadPdf(Guid id, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        var detail = await _quotationService.GetByIdAsync(id, userId, isStaff, cancellationToken);
        var bytes = _pdfService.GenerateQuotationPdf(detail);
        return File(bytes, "application/pdf", $"{detail.QuotationNumber}.pdf");
    }
}
