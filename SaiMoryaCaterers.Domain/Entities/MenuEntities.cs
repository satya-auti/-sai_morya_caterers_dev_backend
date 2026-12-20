using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Domain.Entities;

public class MenuCategory : SoftDeletableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<FoodItem> FoodItems { get; set; } = new List<FoodItem>();
}

public class FoodItem : SoftDeletableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? MarathiName { get; set; }

    public Guid MenuCategoryId { get; set; }
    public MenuCategory MenuCategory { get; set; } = null!;

    public string? Description { get; set; }
    public FoodType FoodType { get; set; } = FoodType.Vegetarian;
    public string SuitableMealTypes { get; set; } = string.Empty;
    public string? PreparationNotes { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<MenuPackageItem> MenuPackageItems { get; set; } = new List<MenuPackageItem>();
}

public class MenuPackage : SoftDeletableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string PackageCategory { get; set; } = string.Empty;

    public Guid? FunctionTypeId { get; set; }
    public FunctionType? FunctionType { get; set; }

    public decimal PricePerPerson { get; set; }
    public int MinGuestCount { get; set; } = 50;
    public int? MaxGuestCount { get; set; }
    public decimal AdditionalCharges { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<MenuPackageItem> PackageItems { get; set; } = new List<MenuPackageItem>();
}

public class MenuPackageItem
{
    public Guid MenuPackageId { get; set; }
    public MenuPackage MenuPackage { get; set; } = null!;

    public Guid FoodItemId { get; set; }
    public FoodItem FoodItem { get; set; } = null!;

    public int DisplayOrder { get; set; }
}
