using SaiMoryaCaterers.Domain.Common;

namespace SaiMoryaCaterers.Domain.Entities;

public class CustomerProfile : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string CustomerCode { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string VillageOrCity { get; set; } = string.Empty;
    public string Taluka { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string State { get; set; } = "Maharashtra";
    public string PinCode { get; set; } = string.Empty;
    public DateTime RegistrationDateUtc { get; set; } = DateTime.UtcNow;
}
