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
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RecipeDto>>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<RecipeDto>>.Ok(await _service.GetAllAsync(cancellationToken)));
    }

    [HttpGet("food-item/{foodItemId:guid}")]
    public async Task<ActionResult<ApiResponse<RecipeDto?>>> GetByFoodItem(Guid foodItemId, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<RecipeDto?>.Ok(await _service.GetByFoodItemIdAsync(foodItemId, cancellationToken)));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<RecipeDto>>> Save(
        [FromBody] SaveRecipeRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<RecipeDto>.Ok(await _service.SaveRecipeAsync(request, cancellationToken), "Recipe saved."));
    }
}
