using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Domain.Entities;

public class EmployeeProfile : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string EmployeeCode { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public string Address { get; set; } = string.Empty;
    public string VillageOrCity { get; set; } = string.Empty;
    public string Taluka { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string State { get; set; } = "Maharashtra";
    public string PinCode { get; set; } = string.Empty;
    public DateOnly JoiningDate { get; set; }

    public EmployeeType EmployeeType { get; set; } = EmployeeType.DailyWage;
    public EmployeeSkillCategory SkillCategory { get; set; } = EmployeeSkillCategory.Other;

    public decimal DefaultDailyRate { get; set; }
    public decimal DefaultOvertimeRate { get; set; }

    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactNumber { get; set; }
    public string? BankAccountDetails { get; set; }
    public string? UpiId { get; set; }
    public string? Notes { get; set; }
}
