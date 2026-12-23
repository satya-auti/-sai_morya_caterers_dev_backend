using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Domain.Entities;

public class MeasurementUnit : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public MeasurementUnitType UnitType { get; set; }
    public MeasurementUnitType BaseUnitType { get; set; }
    public decimal ConversionFactorToBase { get; set; } = 1m;
}

public class Ingredient : SoftDeletableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? MarathiName { get; set; }
    public IngredientCategory Category { get; set; }
    public MeasurementUnitType BaseUnit { get; set; } = MeasurementUnitType.Kilogram;
    public MeasurementUnitType PurchaseUnit { get; set; } = MeasurementUnitType.Kilogram;
    public decimal UnitConversionFactor { get; set; } = 1m;
    public decimal DefaultPurchaseRate { get; set; }
    public string? DefaultSupplierName { get; set; }
    public decimal MinimumStockLevel { get; set; }
    public decimal AvailableStockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Recipe : AuditableEntity
{
    public Guid FoodItemId { get; set; }
    public FoodItem FoodItem { get; set; } = null!;

    public string RecipeName { get; set; } = "Standard Recipe";
    public int StandardServingCount { get; set; } = 100;
    public string? PreparationNotes { get; set; }
    public bool IsDefault { get; set; } = true;
    public bool IsActive { get; set; } = true;

    public ICollection<RecipeIngredient> Ingredients { get; set; } = new List<RecipeIngredient>();
}

public class RecipeIngredient : BaseEntity
{
    public Guid RecipeId { get; set; }
    public Recipe Recipe { get; set; } = null!;

    public Guid IngredientId { get; set; }
    public Ingredient Ingredient { get; set; } = null!;

    public decimal RequiredQuantity { get; set; }
    public MeasurementUnitType Unit { get; set; }
    public decimal WastagePercentage { get; set; }
    public string? Notes { get; set; }
}

public class KiranaList : AuditableEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int VersionNumber { get; set; } = 1;
    public bool IsLocked { get; set; }
    public decimal TotalEstimatedCost { get; set; }
    public decimal TotalActualCost { get; set; }
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<KiranaListItem> Items { get; set; } = new List<KiranaListItem>();
    public ICollection<KiranaListVersion> Versions { get; set; } = new List<KiranaListVersion>();
}

public class KiranaListItem : BaseEntity
{
    public Guid KiranaListId { get; set; }
    public KiranaList KiranaList { get; set; } = null!;

    public Guid IngredientId { get; set; }
    public Ingredient Ingredient { get; set; } = null!;

    public string IngredientName { get; set; } = string.Empty;
    public string? MarathiName { get; set; }
    public IngredientCategory Category { get; set; }

    public decimal CalculatedQuantity { get; set; }
    public decimal AdditionalQuantity { get; set; }
    public decimal FinalRequiredQuantity { get; set; }
    public decimal AvailableStock { get; set; }
    public decimal PurchaseQuantity { get; set; }
    public MeasurementUnitType Unit { get; set; }

    public decimal EstimatedUnitRate { get; set; }
    public decimal ActualUnitRate { get; set; }
    public decimal EstimatedTotalAmount { get; set; }
    public decimal ActualTotalAmount { get; set; }

    public KiranaPurchaseStatus PurchaseStatus { get; set; } = KiranaPurchaseStatus.Pending;
    public string? SupplierName { get; set; }
    public string? Remarks { get; set; }
    public bool IsManuallyModified { get; set; }
    public Guid? ModifiedByUserId { get; set; }
    public DateTime? ModifiedAtUtc { get; set; }
}

public class KiranaListVersion : BaseEntity
{
    public Guid KiranaListId { get; set; }
    public KiranaList KiranaList { get; set; } = null!;

    public int VersionNumber { get; set; }
    public string SnapshotJson { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
