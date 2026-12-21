using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Operations;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardAndReportService _service;
    private readonly ICurrentUserService _currentUserService;

    public DashboardController(IDashboardAndReportService service, ICurrentUserService currentUserService)
    {
        _service = service;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<DashboardSummaryDto>>> Get(CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var role = _currentUserService.Roles.FirstOrDefault() ?? "Customer";
        return Ok(ApiResponse<DashboardSummaryDto>.Ok(await _service.GetDashboardAsync(userId, role, cancellationToken)));
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Manager")]
public sealed class ReportsController : ControllerBase
{
    private readonly IDashboardAndReportService _service;
    private readonly IPdfExportService _pdfService;

    public ReportsController(IDashboardAndReportService service, IPdfExportService pdfService)
    {
        _service = service;
        _pdfService = pdfService;
    }

    [HttpGet("business")]
    public async Task<ActionResult<ApiResponse<BusinessReportDto>>> GetBusinessReport(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var from = fromDate ?? new DateOnly(DateTime.UtcNow.Year, 1, 1);
        var to = toDate ?? new DateOnly(DateTime.UtcNow.Year + 1, 12, 31);
        return Ok(ApiResponse<BusinessReportDto>.Ok(await _service.GetBusinessReportAsync(from, to, cancellationToken)));
    }

    [HttpGet("business/excel")]
    public async Task<IActionResult> ExportBusinessReportExcel(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var from = fromDate ?? new DateOnly(DateTime.UtcNow.Year, 1, 1);
        var to = toDate ?? new DateOnly(DateTime.UtcNow.Year + 1, 12, 31);
        var report = await _service.GetBusinessReportAsync(from, to, cancellationToken);
        var bytes = _service.ExportBusinessReportExcel(report);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Business-Report-{from:yyyyMMdd}-{to:yyyyMMdd}.xlsx");
    }

    [HttpGet("business/pdf")]
    public async Task<IActionResult> ExportBusinessReportPdf(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var from = fromDate ?? new DateOnly(DateTime.UtcNow.Year, 1, 1);
        var to = toDate ?? new DateOnly(DateTime.UtcNow.Year + 1, 12, 31);
        var report = await _service.GetBusinessReportAsync(from, to, cancellationToken);
        var bytes = _pdfService.GenerateBusinessReportPdf(report);
        return File(bytes, "application/pdf", $"Business-Report-{from:yyyyMMdd}-{to:yyyyMMdd}.pdf");
    }
}
