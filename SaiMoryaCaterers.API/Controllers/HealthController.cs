using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    private readonly IDateTimeService _dateTimeService;

    public HealthController(IDateTimeService dateTimeService)
    {
        _dateTimeService = dateTimeService;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var status = new
        {
            Service = "Sai Morya Caterers API",
            Status = "Healthy",
            UtcNow = _dateTimeService.UtcNow,
            IstNow = _dateTimeService.IstNow
        };

        return Ok(ApiResponse<object>.Ok(status, "API is running."));
    }
}
