using SaiMoryaCaterers.Domain.Common;

namespace SaiMoryaCaterers.Domain.Entities;

public class LoginHistory : BaseEntity
{
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public string IdentifierAttempted { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string? FailureReason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime AttemptedAtUtc { get; set; } = DateTime.UtcNow;
}
