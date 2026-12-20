using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Menus;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/function-types")]
[Authorize]
public sealed class FunctionTypesController : ControllerBase
{
    private readonly IFunctionTypeService _service;

    public FunctionTypesController(IFunctionTypeService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<FunctionTypeDto>>>> GetAll(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var items = await _service.GetAllAsync(activeOnly, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<FunctionTypeDto>>.Ok(items));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<FunctionTypeDto>>> Create(
        [FromBody] SaveFunctionTypeRequest request,
        [FromServices] IValidator<SaveFunctionTypeRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<FunctionTypeDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var created = await _service.CreateAsync(request, cancellationToken);
        return Ok(ApiResponse<FunctionTypeDto>.Ok(created, "Function type created."));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<FunctionTypeDto>>> Update(
        Guid id,
        [FromBody] SaveFunctionTypeRequest request,
        [FromServices] IValidator<SaveFunctionTypeRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<FunctionTypeDto>.Fail("Validation failed.", validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var updated = await _service.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<FunctionTypeDto>.Ok(updated, "Function type updated."));
    }
}
