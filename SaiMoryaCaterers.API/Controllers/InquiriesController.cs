using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Inquiries;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class InquiriesController : ControllerBase
{
    private readonly IInquiryService _inquiryService;
    private readonly ICurrentUserService _currentUserService;

    public InquiriesController(IInquiryService inquiryService, ICurrentUserService currentUserService)
    {
        _inquiryService = inquiryService;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<ApiResponse<InquiryDetailDto>>> Create(
        [FromBody] CreateInquiryRequest request,
        [FromServices] IValidator<CreateInquiryRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<InquiryDetailDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var created = await _inquiryService.CreateInquiryAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<InquiryDetailDto>.Ok(created, "Inquiry submitted successfully."));
    }

    [HttpGet]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<ActionResult<ApiResponse<PagedResult<InquiryListItemDto>>>> GetAll(
        [FromQuery] InquiryQueryRequest query,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        var result = await _inquiryService.GetInquiriesAsync(userId, isStaff, query, cancellationToken);
        return Ok(ApiResponse<PagedResult<InquiryListItemDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Customer,Manager,Admin")]
    public async Task<ActionResult<ApiResponse<InquiryDetailDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var isStaff = _currentUserService.IsInRole("Admin") || _currentUserService.IsInRole("Manager");
        var detail = await _inquiryService.GetInquiryByIdAsync(id, userId, isStaff, cancellationToken);
        return Ok(ApiResponse<InquiryDetailDto>.Ok(detail));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<ActionResult<ApiResponse<InquiryDetailDto>>> UpdateStatus(
        Guid id,
        [FromBody] UpdateInquiryStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _inquiryService.UpdateInquiryStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse<InquiryDetailDto>.Ok(updated, "Inquiry status updated."));
    }
}
