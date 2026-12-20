using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Application.DTOs.Users;

public sealed class UserQueryRequest : PagedRequest
{
    public UserRoleType? Role { get; set; }
    public AccountStatus? Status { get; set; }
}

public sealed record CreateUserRequest(
    string FirstName,
    string LastName,
    string Email,
    string PrimaryMobile,
    string? AlternateMobile,
    string? WhatsAppNumber,
    UserRoleType Role,
    string Password,
    // Optional Manager fields
    string? Department,
    decimal? MonthlySalary,
    // Optional Employee fields
    EmployeeType? EmployeeType,
    EmployeeSkillCategory? SkillCategory,
    decimal? DefaultDailyRate,
    decimal? DefaultOvertimeRate,
    string? Address,
    string? VillageOrCity,
    string? Taluka,
    string? District,
    string? State,
    string? PinCode,
    string? EmergencyContactName,
    string? EmergencyContactNumber,
    string? UpiId);

public sealed record UpdateUserRequest(
    string FirstName,
    string LastName,
    string PrimaryMobile,
    string? AlternateMobile,
    string? WhatsAppNumber,
    UserRoleType Role);

public sealed record UpdateUserStatusRequest(
    AccountStatus Status);

public sealed record AdminResetPasswordRequest(
    string NewPassword);

public sealed record UserListItemDto(
    Guid Id,
    string FullName,
    string Email,
    string PrimaryMobile,
    IReadOnlyList<string> Roles,
    AccountStatus Status,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);

public sealed record LoginHistoryDto(
    Guid Id,
    string IdentifierAttempted,
    bool IsSuccess,
    string? FailureReason,
    string? IpAddress,
    DateTime AttemptedAtUtc);
