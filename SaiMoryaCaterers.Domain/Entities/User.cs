using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Domain.Entities;

public class User : SoftDeletableEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;

    public string PrimaryMobile { get; set; } = string.Empty;
    public string? AlternateMobile { get; set; }
    public string? WhatsAppNumber { get; set; }

    public string PasswordHash { get; set; } = string.Empty;
    public AccountStatus Status { get; set; } = AccountStatus.Active;

    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public string? PasswordResetTokenHash { get; set; }
    public DateTime? PasswordResetTokenExpiresUtc { get; set; }

    public uint RowVersion { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<LoginHistory> LoginHistories { get; set; } = new List<LoginHistory>();

    public CustomerProfile? CustomerProfile { get; set; }
    public ManagerProfile? ManagerProfile { get; set; }
    public EmployeeProfile? EmployeeProfile { get; set; }
}
