using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Menus;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class MenusController : ControllerBase
{
    private readonly IMenuService _menuService;

    public MenusController(IMenuService menuService)
    {
        _menuService = menuService;
    }

    [HttpGet("categories")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MenuCategoryDto>>>> GetCategories(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var data = await _menuService.GetCategoriesAsync(activeOnly, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<MenuCategoryDto>>.Ok(data));
    }

    [HttpPost("categories")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<MenuCategoryDto>>> CreateCategory(
        [FromBody] SaveMenuCategoryRequest request,
        [FromServices] IValidator<SaveMenuCategoryRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<MenuCategoryDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var created = await _menuService.CreateCategoryAsync(request, cancellationToken);
        return Ok(ApiResponse<MenuCategoryDto>.Ok(created, "Menu category created."));
    }

    [HttpPut("categories/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<MenuCategoryDto>>> UpdateCategory(
        Guid id,
        [FromBody] SaveMenuCategoryRequest request,
        [FromServices] IValidator<SaveMenuCategoryRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<MenuCategoryDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var updated = await _menuService.UpdateCategoryAsync(id, request, cancellationToken);
        return Ok(ApiResponse<MenuCategoryDto>.Ok(updated, "Menu category updated."));
    }

    [HttpGet("food-items")]
    public async Task<ActionResult<ApiResponse<PagedResult<FoodItemDto>>>> GetFoodItems(
        [FromQuery] FoodItemQueryRequest query,
        CancellationToken cancellationToken)
    {
        var data = await _menuService.GetFoodItemsAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<FoodItemDto>>.Ok(data));
    }

    [HttpPost("food-items")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<FoodItemDto>>> CreateFoodItem(
        [FromBody] SaveFoodItemRequest request,
        [FromServices] IValidator<SaveFoodItemRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<FoodItemDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var created = await _menuService.CreateFoodItemAsync(request, cancellationToken);
        return Ok(ApiResponse<FoodItemDto>.Ok(created, "Food item created."));
    }

    [HttpPut("food-items/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<FoodItemDto>>> UpdateFoodItem(
        Guid id,
        [FromBody] SaveFoodItemRequest request,
        [FromServices] IValidator<SaveFoodItemRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<FoodItemDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var updated = await _menuService.UpdateFoodItemAsync(id, request, cancellationToken);
        return Ok(ApiResponse<FoodItemDto>.Ok(updated, "Food item updated."));
    }

    [HttpGet("packages")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MenuPackageDto>>>> GetPackages(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var data = await _menuService.GetPackagesAsync(activeOnly, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<MenuPackageDto>>.Ok(data));
    }

    [HttpPost("packages")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<MenuPackageDto>>> CreatePackage(
        [FromBody] SaveMenuPackageRequest request,
        [FromServices] IValidator<SaveMenuPackageRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<MenuPackageDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var created = await _menuService.CreatePackageAsync(request, cancellationToken);
        return Ok(ApiResponse<MenuPackageDto>.Ok(created, "Menu package created."));
    }

    [HttpPut("packages/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<MenuPackageDto>>> UpdatePackage(
        Guid id,
        [FromBody] SaveMenuPackageRequest request,
        [FromServices] IValidator<SaveMenuPackageRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<MenuPackageDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var updated = await _menuService.UpdatePackageAsync(id, request, cancellationToken);
        return Ok(ApiResponse<MenuPackageDto>.Ok(updated, "Menu package updated."));
    }
}
