using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Auth;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private const int MaxFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly IApplicationDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IDateTimeService _dateTimeService;
    private readonly IEmailService _emailService;

    public AuthService(
        IApplicationDbContext dbContext,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IDateTimeService dateTimeService,
        IEmailService emailService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _dateTimeService = dateTimeService;
        _emailService = emailService;
    }

    public async Task<AuthResponse> RegisterCustomerAsync(
        RegisterCustomerRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var mobile = request.PrimaryMobile.Trim();

        if (await _dbContext.Users.IgnoreQueryFilters().AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            throw new BusinessRuleException("An account with this email address already exists.");
        }

        if (await _dbContext.Users.IgnoreQueryFilters().AnyAsync(u => u.PrimaryMobile == mobile, cancellationToken))
        {
            throw new BusinessRuleException("An account with this primary mobile number already exists.");
        }

        var customerRole = await _dbContext.Roles
            .FirstOrDefaultAsync(r => r.NormalizedName == UserRoleType.Customer.ToString().ToUpperInvariant(), cancellationToken)
            ?? throw new DomainException("Customer role is not configured.");

        var now = _dateTimeService.UtcNow;
        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            FullName = $"{request.FirstName.Trim()} {request.LastName.Trim()}",
            Email = request.Email.Trim().ToLowerInvariant(),
            NormalizedEmail = normalizedEmail,
            PrimaryMobile = mobile,
            AlternateMobile = request.AlternateMobile?.Trim(),
            WhatsAppNumber = string.IsNullOrWhiteSpace(request.WhatsAppNumber) ? mobile : request.WhatsAppNumber.Trim(),
            Status = AccountStatus.Active,
            LastLoginAtUtc = now
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        var customerCount = await _dbContext.CustomerProfiles.CountAsync(cancellationToken) + 1;
        var customerProfile = new CustomerProfile
        {
            UserId = user.Id,
            CustomerCode = $"SMC-CUST-{customerCount:D4}",
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = request.AddressLine2?.Trim(),
            VillageOrCity = request.VillageOrCity.Trim(),
            Taluka = request.Taluka.Trim(),
            District = request.District.Trim(),
            State = request.State.Trim(),
            PinCode = request.PinCode.Trim(),
            RegistrationDateUtc = now
        };

        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);

        await _dbContext.Users.AddAsync(user, cancellationToken);
        await _dbContext.UserRoles.AddAsync(new UserRole
        {
            UserId = user.Id,
            RoleId = customerRole.Id,
            AssignedAtUtc = now
        }, cancellationToken);
        await _dbContext.CustomerProfiles.AddAsync(customerProfile, cancellationToken);

        var roles = new[] { customerRole.Name };
        var (accessToken, accessExp) = _jwtTokenGenerator.GenerateAccessToken(user, roles);
        var (rawRefresh, refreshHash, refreshExp) = _jwtTokenGenerator.GenerateRefreshToken();

        await _dbContext.RefreshTokens.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = refreshExp,
            CreatedAtUtc = now,
            CreatedByIp = ipAddress
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AuthResponse(
            accessToken,
            accessExp,
            rawRefresh,
            refreshExp,
            MapUserSummary(user, roles));
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var identifier = request.Identifier.Trim();
        var normalizedIdentifier = identifier.ToUpperInvariant();
        var now = _dateTimeService.UtcNow;

        var user = await _dbContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(
                u => u.NormalizedEmail == normalizedIdentifier || u.PrimaryMobile == identifier,
                cancellationToken);

        if (user is null)
        {
            await RecordLoginHistoryAsync(null, identifier, false, "User not found", ipAddress, userAgent, now, cancellationToken);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        if (user.Status is AccountStatus.Inactive or AccountStatus.Suspended)
        {
            await RecordLoginHistoryAsync(user.Id, identifier, false, $"Account status is {user.Status}", ipAddress, userAgent, now, cancellationToken);
            throw new BusinessRuleException("Your account is currently inactive. Please contact Sai Morya Caterers support.");
        }

        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > now)
        {
            await RecordLoginHistoryAsync(user.Id, identifier, false, "Account locked", ipAddress, userAgent, now, cancellationToken);
            throw new BusinessRuleException($"Account is temporarily locked due to repeated failed attempts. Try again after {user.LockoutEndUtc.Value:HH:mm} UTC.");
        }

        var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verifyResult == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedLoginAttempts)
            {
                user.LockoutEndUtc = now.Add(LockoutDuration);
                user.Status = AccountStatus.Locked;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await RecordLoginHistoryAsync(user.Id, identifier, false, "Invalid password", ipAddress, userAgent, now, cancellationToken);
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        if (verifyResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        if (user.Status == AccountStatus.Locked)
        {
            user.Status = AccountStatus.Active;
        }
        user.LastLoginAtUtc = now;

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToArray();
        var (accessToken, accessExp) = _jwtTokenGenerator.GenerateAccessToken(user, roles);
        var (rawRefresh, refreshHash, refreshExp) = _jwtTokenGenerator.GenerateRefreshToken();

        await _dbContext.RefreshTokens.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            ExpiresAtUtc = refreshExp,
            CreatedAtUtc = now,
            CreatedByIp = ipAddress
        }, cancellationToken);

        await RecordLoginHistoryAsync(user.Id, identifier, true, null, ipAddress, userAgent, now, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken,
            accessExp,
            rawRefresh,
            refreshExp,
            MapUserSummary(user, roles));
    }

    public async Task<AuthResponse> RefreshTokenAsync(
        string refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = _jwtTokenGenerator.HashToken(refreshToken);
        var now = _dateTimeService.UtcNow;

        var existingToken = await _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .ThenInclude(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        if (existingToken.IsRevoked)
        {
            // Token reuse detected: revoke all active tokens for this user
            var activeTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.UserId == existingToken.UserId && rt.RevokedAtUtc == null && rt.ExpiresAtUtc > now)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAtUtc = now;
                token.RevokedByIp = ipAddress;
                token.ReasonRevoked = "Attempted reuse of revoked refresh token";
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedAccessException("Refresh token has been revoked.");
        }

        if (existingToken.IsExpired)
        {
            throw new UnauthorizedAccessException("Refresh token has expired.");
        }

        var user = existingToken.User;
        if (user.Status != AccountStatus.Active)
        {
            throw new BusinessRuleException("User account is not active.");
        }

        var (rawNewRefresh, newRefreshHash, newRefreshExp) = _jwtTokenGenerator.GenerateRefreshToken();

        existingToken.RevokedAtUtc = now;
        existingToken.RevokedByIp = ipAddress;
        existingToken.ReplacedByTokenHash = newRefreshHash;
        existingToken.ReasonRevoked = "Replaced by new token";

        await _dbContext.RefreshTokens.AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = newRefreshHash,
            ExpiresAtUtc = newRefreshExp,
            CreatedAtUtc = now,
            CreatedByIp = ipAddress
        }, cancellationToken);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToArray();
        var (accessToken, accessExp) = _jwtTokenGenerator.GenerateAccessToken(user, roles);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken,
            accessExp,
            rawNewRefresh,
            newRefreshExp,
            MapUserSummary(user, roles));
    }

    public async Task LogoutAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var tokenHash = _jwtTokenGenerator.HashToken(refreshToken);
        var existingToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is not null && existingToken.IsActive)
        {
            existingToken.RevokedAtUtc = _dateTimeService.UtcNow;
            existingToken.RevokedByIp = ipAddress;
            existingToken.ReasonRevoked = "User logged out";
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<string?> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null)
        {
            // Do not reveal whether an email exists
            return null;
        }

        var rawResetToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        user.PasswordResetTokenHash = _jwtTokenGenerator.HashToken(rawResetToken);
        user.PasswordResetTokenExpiresUtc = _dateTimeService.UtcNow.AddMinutes(30);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _emailService.SendEmailAsync(
            user.Email,
            "Sai Morya Caterers - Password Reset",
            $"Use this token to reset your password: {rawResetToken}",
            cancellationToken);

        return rawResetToken;
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var tokenHash = _jwtTokenGenerator.HashToken(request.Token.Trim());
        var now = _dateTimeService.UtcNow;

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken)
            ?? throw new BusinessRuleException("Invalid password reset request.");

        if (user.PasswordResetTokenHash != tokenHash ||
            !user.PasswordResetTokenExpiresUtc.HasValue ||
            user.PasswordResetTokenExpiresUtc.Value < now)
        {
            throw new BusinessRuleException("Password reset token is invalid or has expired.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenExpiresUtc = null;
        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        if (user.Status == AccountStatus.Locked)
        {
            user.Status = AccountStatus.Active;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        var verify = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verify == PasswordVerificationResult.Failed)
        {
            throw new BusinessRuleException("Current password is incorrect.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.CustomerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        return MapProfile(user);
    }

    public async Task<ProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.CustomerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), userId);

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.FullName = $"{user.FirstName} {user.LastName}";
        user.AlternateMobile = request.AlternateMobile?.Trim();
        user.WhatsAppNumber = request.WhatsAppNumber?.Trim();

        if (user.CustomerProfile is not null)
        {
            if (!string.IsNullOrWhiteSpace(request.AddressLine1)) user.CustomerProfile.AddressLine1 = request.AddressLine1.Trim();
            user.CustomerProfile.AddressLine2 = request.AddressLine2?.Trim();
            if (!string.IsNullOrWhiteSpace(request.VillageOrCity)) user.CustomerProfile.VillageOrCity = request.VillageOrCity.Trim();
            if (!string.IsNullOrWhiteSpace(request.Taluka)) user.CustomerProfile.Taluka = request.Taluka.Trim();
            if (!string.IsNullOrWhiteSpace(request.District)) user.CustomerProfile.District = request.District.Trim();
            if (!string.IsNullOrWhiteSpace(request.State)) user.CustomerProfile.State = request.State.Trim();
            if (!string.IsNullOrWhiteSpace(request.PinCode)) user.CustomerProfile.PinCode = request.PinCode.Trim();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapProfile(user);
    }

    private async Task RecordLoginHistoryAsync(
        Guid? userId,
        string identifier,
        bool isSuccess,
        string? failureReason,
        string? ipAddress,
        string? userAgent,
        DateTime attemptedAtUtc,
        CancellationToken cancellationToken)
    {
        await _dbContext.LoginHistories.AddAsync(new LoginHistory
        {
            UserId = userId,
            IdentifierAttempted = identifier,
            IsSuccess = isSuccess,
            FailureReason = failureReason,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            AttemptedAtUtc = attemptedAtUtc
        }, cancellationToken);

        if (!isSuccess)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static UserSummaryDto MapUserSummary(User user, IReadOnlyList<string> roles) =>
        new(user.Id, user.FirstName, user.LastName, user.FullName, user.Email, user.PrimaryMobile, roles, user.Status);

    private static ProfileDto MapProfile(User user) =>
        new(
            user.Id,
            user.FirstName,
            user.LastName,
            user.FullName,
            user.Email,
            user.PrimaryMobile,
            user.AlternateMobile,
            user.WhatsAppNumber,
            user.Status,
            user.UserRoles.Select(ur => ur.Role.Name).ToArray(),
            user.LastLoginAtUtc,
            user.CustomerProfile is null
                ? null
                : new CustomerAddressDto(
                    user.CustomerProfile.CustomerCode,
                    user.CustomerProfile.AddressLine1,
                    user.CustomerProfile.AddressLine2,
                    user.CustomerProfile.VillageOrCity,
                    user.CustomerProfile.Taluka,
                    user.CustomerProfile.District,
                    user.CustomerProfile.State,
                    user.CustomerProfile.PinCode,
                    user.CustomerProfile.RegistrationDateUtc));
}
