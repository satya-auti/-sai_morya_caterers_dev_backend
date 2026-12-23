using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Kirana;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Manager")]
public sealed class RecipesController : ControllerBase
{
    private readonly IRecipeService _service;

    public RecipesController(IRecipeService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RecipeDto>>>> GetAll(
        [FromQuery] bool includeInactive = true,
        CancellationToken cancellationToken = default)
    {
        return Ok(ApiResponse<IReadOnlyList<RecipeDto>>.Ok(await _service.GetAllAsync(includeInactive, cancellationToken)));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<RecipeDto?>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<RecipeDto?>.Ok(await _service.GetByIdAsync(id, cancellationToken)));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<RecipeDto>>> Save(
        [FromBody] SaveRecipeRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<RecipeDto>.Ok(await _service.SaveRecipeAsync(request, cancellationToken), "Recipe saved."));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<RecipeDto>>> SetStatus(
        Guid id,
        [FromQuery] bool isActive,
        CancellationToken cancellationToken)
    {
        var updated = await _service.SetActiveStatusAsync(id, isActive, cancellationToken);
        return Ok(ApiResponse<RecipeDto>.Ok(updated, isActive ? "Recipe enabled." : "Recipe disabled."));
    }
}
