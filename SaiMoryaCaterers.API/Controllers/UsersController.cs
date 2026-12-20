using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Users;

namespace SaiMoryaCaterers.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserManagementService _userManagementService;
    private readonly ICurrentUserService _currentUserService;

    public UsersController(
        IUserManagementService userManagementService,
        ICurrentUserService currentUserService)
    {
        _userManagementService = userManagementService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<UserListItemDto>>>> GetUsers(
        [FromQuery] UserQueryRequest query,
        CancellationToken cancellationToken)
    {
        var result = await _userManagementService.GetUsersAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<UserListItemDto>>.Ok(result));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<UserListItemDto>>> CreateUser(
        [FromBody] CreateUserRequest request,
        [FromServices] IValidator<CreateUserRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(ApiResponse<UserListItemDto>.Fail(
                "Validation failed.",
                validation.Errors.Select(e => e.ErrorMessage).ToArray()));
        }

        var adminId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var user = await _userManagementService.CreateUserAsync(request, adminId, cancellationToken);
        return CreatedAtAction(nameof(GetUsers), new { id = user.Id }, ApiResponse<UserListItemDto>.Ok(user, "User created successfully."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<UserListItemDto>>> UpdateUser(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var adminId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        var user = await _userManagementService.UpdateUserAsync(id, request, adminId, cancellationToken);
        return Ok(ApiResponse<UserListItemDto>.Ok(user, "User updated successfully."));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<object>>> UpdateStatus(
        Guid id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        var adminId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        await _userManagementService.UpdateUserStatusAsync(id, request, adminId, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }, "User status updated successfully."));
    }

    [HttpPost("{id:guid}/reset-password")]
    public async Task<ActionResult<ApiResponse<object>>> ResetPassword(
        Guid id,
        [FromBody] AdminResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var adminId = _currentUserService.UserId ?? throw new UnauthorizedAccessException();
        await _userManagementService.AdminResetPasswordAsync(id, request, adminId, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }, "User password reset successfully."));
    }

    [HttpGet("{id:guid}/login-history")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LoginHistoryDto>>>> GetLoginHistory(
        Guid id,
        CancellationToken cancellationToken)
    {
        var history = await _userManagementService.GetUserLoginHistoryAsync(id, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<LoginHistoryDto>>.Ok(history));
    }
}
