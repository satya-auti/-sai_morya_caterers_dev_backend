using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Kirana;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Manager")]
public sealed class KiranaController : ControllerBase
{
    private readonly IKiranaService _kiranaService;
    private readonly IPdfExportService _pdfService;
    private readonly IExcelExportService _excelService;
    private readonly ICurrentUserService _currentUserService;

    public KiranaController(
        IKiranaService kiranaService,
        IPdfExportService pdfService,
        IExcelExportService excelService,
        ICurrentUserService currentUserService)
    {
        _kiranaService = kiranaService;
        _pdfService = pdfService;
        _excelService = excelService;
        _currentUserService = currentUserService;
    }

    [HttpGet("order/{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<KiranaListDetailDto?>>> GetByOrder(Guid orderId, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<KiranaListDetailDto?>.Ok(await _kiranaService.GetByOrderIdAsync(orderId, cancellationToken)));
    }

    [HttpGet("order/{orderId:guid}/recipe-options")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrderDishRecipeOptionDto>>>> GetOrderRecipeOptions(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<OrderDishRecipeOptionDto>>.Ok(
            await _kiranaService.GetOrderRecipeOptionsAsync(orderId, cancellationToken)));
    }

    [HttpPost("order/{orderId:guid}/generate")]
    public async Task<ActionResult<ApiResponse<KiranaListDetailDto>>> Generate(
        Guid orderId,
        [FromQuery] bool forceOverwrite = false,
        [FromBody] GenerateKiranaRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var overwrite = forceOverwrite || (request?.ForceOverwrite ?? false);
        var result = await _kiranaService.GenerateForOrderAsync(orderId, userId, overwrite, request?.SelectedRecipes, cancellationToken);
        return Ok(ApiResponse<KiranaListDetailDto>.Ok(result, $"Kirana list v{result.VersionNumber} generated."));
    }

    [HttpPut("{kiranaListId:guid}/items/{itemId:guid}")]
    public async Task<ActionResult<ApiResponse<KiranaListDetailDto>>> UpdateItem(
        Guid kiranaListId,
        Guid itemId,
        [FromBody] UpdateKiranaItemRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var result = await _kiranaService.UpdateItemAsync(kiranaListId, itemId, userId, request, cancellationToken);
        return Ok(ApiResponse<KiranaListDetailDto>.Ok(result, "Kirana item updated."));
    }

    [HttpPost("{kiranaListId:guid}/items")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<KiranaListDetailDto>>> AddManualItem(
        Guid kiranaListId,
        [FromBody] AddManualKiranaItemRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var result = await _kiranaService.AddManualItemAsync(kiranaListId, userId, request, cancellationToken);
        return Ok(ApiResponse<KiranaListDetailDto>.Ok(result, "Ingredient added to Kirana list."));
    }

    [HttpPatch("{kiranaListId:guid}/lock")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<KiranaListDetailDto>>> SetLock(
        Guid kiranaListId,
        [FromQuery] bool isLocked,
        CancellationToken cancellationToken)
    {
        var result = await _kiranaService.SetLockAsync(kiranaListId, isLocked, cancellationToken);
        return Ok(ApiResponse<KiranaListDetailDto>.Ok(result, isLocked ? "Kirana list locked." : "Kirana list unlocked."));
    }

    [HttpGet("order/{orderId:guid}/pdf")]
    public async Task<IActionResult> DownloadPdf(
        Guid orderId,
        [FromQuery] bool includeFinancials = false,
        CancellationToken cancellationToken = default)
    {
        if (includeFinancials && !_currentUserService.IsInRole("Admin"))
        {
            return Forbid();
        }

        var kirana = await _kiranaService.GetByOrderIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("KiranaList", orderId);

        var bytes = _pdfService.GenerateKiranaPdf(kirana, includeFinancials);
        var suffix = includeFinancials ? "Internal" : "Purchase";
        return File(bytes, "application/pdf", $"{kirana.OrderNumber}-Kirana-{suffix}.pdf");
    }

    [HttpGet("order/{orderId:guid}/excel")]
    public async Task<IActionResult> DownloadExcel(
        Guid orderId,
        [FromQuery] bool includeFinancials = false,
        CancellationToken cancellationToken = default)
    {
        if (includeFinancials && !_currentUserService.IsInRole("Admin"))
        {
            return Forbid();
        }

        var kirana = await _kiranaService.GetByOrderIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException("KiranaList", orderId);

        var bytes = _excelService.GenerateKiranaExcel(kirana, includeFinancials);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{kirana.OrderNumber}-Kirana.xlsx");
    }

    [HttpGet("order/{orderId:guid}/customer-pdf")]
    public async Task<IActionResult> DownloadCustomerPdf(Guid orderId, CancellationToken cancellationToken)
    {
        var data = await _kiranaService.GetCustomerKiranaExportAsync(orderId, cancellationToken);
        var bytes = _pdfService.GenerateCustomerKiranaPdf(data);
        return File(bytes, "application/pdf", $"{data.OrderNumber}-Customer-Kirana.pdf");
    }

    [HttpGet("order/{orderId:guid}/customer-share-data")]
    public async Task<ActionResult<ApiResponse<CustomerKiranaExportDto>>> GetCustomerShareData(Guid orderId, CancellationToken cancellationToken)
    {
        var data = await _kiranaService.GetCustomerKiranaExportAsync(orderId, cancellationToken);
        return Ok(ApiResponse<CustomerKiranaExportDto>.Ok(data));
    }
}
