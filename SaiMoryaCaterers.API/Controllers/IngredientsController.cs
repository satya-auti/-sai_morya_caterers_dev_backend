using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Kirana;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Manager")]
public sealed class IngredientsController : ControllerBase
{
    private readonly IIngredientService _service;

    public IngredientsController(IIngredientService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<IngredientDto>>>> GetAll(
        [FromQuery] IngredientQueryRequest query,
        CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<PagedResult<IngredientDto>>.Ok(await _service.GetAllAsync(query, cancellationToken)));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<IngredientDto>>> Create(
        [FromBody] SaveIngredientRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IngredientDto>.Ok(await _service.CreateAsync(request, cancellationToken), "Ingredient created."));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<IngredientDto>>> Update(
        Guid id,
        [FromBody] SaveIngredientRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IngredientDto>.Ok(await _service.UpdateAsync(id, request, cancellationToken), "Ingredient updated."));
    }
}
