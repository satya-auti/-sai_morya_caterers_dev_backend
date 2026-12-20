using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Application.DTOs.Auth;

public sealed record RegisterCustomerRequest(
    string FirstName,
    string LastName,
    string Email,
    string PrimaryMobile,
    string? AlternateMobile,
    string? WhatsAppNumber,
    string AddressLine1,
    string? AddressLine2,
    string VillageOrCity,
    string Taluka,
    string District,
    string State,
    string PinCode,
    string Password,
    string ConfirmPassword);

public sealed record LoginRequest(
    string Identifier,
    string Password);

public sealed record RefreshTokenRequest(
    string RefreshToken);

public sealed record ForgotPasswordRequest(
    string Email);

public sealed record ResetPasswordRequest(
    string Email,
    string Token,
    string NewPassword,
    string ConfirmNewPassword);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword);

public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string? AlternateMobile,
    string? WhatsAppNumber,
    string? AddressLine1,
    string? AddressLine2,
    string? VillageOrCity,
    string? Taluka,
    string? District,
    string? State,
    string? PinCode);

public sealed record UserSummaryDto(
    Guid Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string PrimaryMobile,
    IReadOnlyList<string> Roles,
    AccountStatus Status);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    UserSummaryDto User);

public sealed record ProfileDto(
    Guid Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string PrimaryMobile,
    string? AlternateMobile,
    string? WhatsAppNumber,
    AccountStatus Status,
    IReadOnlyList<string> Roles,
    DateTime? LastLoginAtUtc,
    CustomerAddressDto? CustomerAddress);

public sealed record CustomerAddressDto(
    string CustomerCode,
    string AddressLine1,
    string? AddressLine2,
    string VillageOrCity,
    string Taluka,
    string District,
    string State,
    string PinCode,
    DateTime RegistrationDateUtc);
