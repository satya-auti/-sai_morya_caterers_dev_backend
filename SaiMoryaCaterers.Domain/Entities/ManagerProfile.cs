using SaiMoryaCaterers.Domain.Common;

namespace SaiMoryaCaterers.Domain.Entities;

public class ManagerProfile : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string ManagerCode { get; set; } = string.Empty;
    public string? Department { get; set; }
    public DateOnly JoiningDate { get; set; }
    public decimal? MonthlySalary { get; set; }
    public string? Notes { get; set; }
}
