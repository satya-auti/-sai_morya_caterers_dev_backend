using SaiMoryaCaterers.Domain.Common;

namespace SaiMoryaCaterers.Domain.Entities;

public class FunctionType : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
