using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Auth;
using SaiMoryaCaterers.Application.DTOs.Users;
using SaiMoryaCaterers.Domain.Entities;

namespace SaiMoryaCaterers.Application.Common.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterCustomerAsync(RegisterCustomerRequest request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken = default);
    Task LogoutAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken = default);
    Task<string?> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task<ProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
}

public interface IUserManagementService
{
    Task<PagedResult<UserListItemDto>> GetUsersAsync(UserQueryRequest query, CancellationToken cancellationToken = default);
    Task<UserListItemDto> CreateUserAsync(CreateUserRequest request, Guid adminUserId, CancellationToken cancellationToken = default);
    Task<UserListItemDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, Guid adminUserId, CancellationToken cancellationToken = default);
    Task UpdateUserStatusAsync(Guid userId, UpdateUserStatusRequest request, Guid adminUserId, CancellationToken cancellationToken = default);
    Task AdminResetPasswordAsync(Guid userId, AdminResetPasswordRequest request, Guid adminUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LoginHistoryDto>> GetUserLoginHistoryAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(User user, IReadOnlyList<string> roles);
    (string RawToken, string TokenHash, DateTime ExpiresAtUtc) GenerateRefreshToken();
    string HashToken(string rawToken);
}

public interface IEmailService
{
    Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
