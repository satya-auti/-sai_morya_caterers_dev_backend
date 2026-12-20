using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Domain.Entities;

public class Inquiry : SoftDeletableEntity
{
    public string InquiryNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public CustomerProfile Customer { get; set; } = null!;

    public string FunctionName { get; set; } = string.Empty;
    public Guid FunctionTypeId { get; set; }
    public FunctionType FunctionType { get; set; } = null!;

    public DateOnly FunctionStartDate { get; set; }
    public DateOnly FunctionEndDate { get; set; }
    public TimeOnly? FunctionStartTime { get; set; }
    public TimeOnly? FunctionEndTime { get; set; }

    public string VenueName { get; set; } = string.Empty;
    public string VenueAddress { get; set; } = string.Empty;
    public string VillageOrCity { get; set; } = string.Empty;
    public string Taluka { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string State { get; set; } = "Maharashtra";
    public string PinCode { get; set; } = string.Empty;
    public string? GoogleMapsLink { get; set; }

    public string ContactPersonName { get; set; } = string.Empty;
    public string ContactMobile { get; set; } = string.Empty;
    public string? AlternateContactNumber { get; set; }

    public int ExpectedTotalGuests { get; set; }
    public string? SpecialRequirements { get; set; }
    public string? AdditionalNotes { get; set; }
    public string? InternalNotes { get; set; }

    public InquiryStatus Status { get; set; } = InquiryStatus.NewInquiry;
    public uint RowVersion { get; set; }

    public ICollection<InquiryMealSchedule> MealSchedules { get; set; } = new List<InquiryMealSchedule>();
    public ICollection<InquiryAdditionalService> AdditionalServices { get; set; } = new List<InquiryAdditionalService>();
}

public class InquiryMealSchedule : BaseEntity
{
    public Guid InquiryId { get; set; }
    public Inquiry Inquiry { get; set; } = null!;

    public DateOnly MealDate { get; set; }
    public MealType MealType { get; set; }
    public TimeOnly? MealStartTime { get; set; }
    public TimeOnly? MealEndTime { get; set; }
    public int ExpectedGuests { get; set; }

    public Guid? MenuPackageId { get; set; }
    public MenuPackage? MenuPackage { get; set; }

    public FoodType FoodTypePreference { get; set; } = FoodType.Vegetarian;
    public bool RequiresJainFood { get; set; }
    public bool RequiresFastingFood { get; set; }

    public string? SpecialFoodInstructions { get; set; }
    public string? AdditionalFoodItemsText { get; set; }
    public string? ServiceRequirements { get; set; }

    public ICollection<InquiryMealMenuItem> SelectedFoodItems { get; set; } = new List<InquiryMealMenuItem>();
}

public class InquiryMealMenuItem
{
    public Guid InquiryMealScheduleId { get; set; }
    public InquiryMealSchedule InquiryMealSchedule { get; set; } = null!;

    public Guid FoodItemId { get; set; }
    public FoodItem FoodItem { get; set; } = null!;

    public string? Notes { get; set; }
}

public class InquiryAdditionalService : BaseEntity
{
    public Guid InquiryId { get; set; }
    public Inquiry Inquiry { get; set; } = null!;

    public string ServiceName { get; set; } = string.Empty;
    public string? Details { get; set; }
}
