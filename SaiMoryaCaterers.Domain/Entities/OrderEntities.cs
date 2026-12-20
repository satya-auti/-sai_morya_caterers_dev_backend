using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Domain.Entities;

public class Order : SoftDeletableEntity
{
    public string OrderNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public CustomerProfile Customer { get; set; } = null!;

    public Guid? InquiryId { get; set; }
    public Inquiry? Inquiry { get; set; }

    public Guid? QuotationId { get; set; }
    public Quotation? Quotation { get; set; }

    public Guid? AssignedManagerId { get; set; }
    public ManagerProfile? AssignedManager { get; set; }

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

    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal RequiredAdvanceAmount { get; set; }

    public OrderStatus OrderStatus { get; set; } = OrderStatus.Tentative;
    public OrderPaymentStatus PaymentStatus { get; set; } = OrderPaymentStatus.Unpaid;

    public string? SpecialRequirements { get; set; }
    public string? OperationalNotes { get; set; }
    public string? CancellationReason { get; set; }

    public uint RowVersion { get; set; }

    public ICollection<OrderMealSchedule> MealSchedules { get; set; } = new List<OrderMealSchedule>();
    public ICollection<OrderAdditionalService> AdditionalServices { get; set; } = new List<OrderAdditionalService>();
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();
}

public class OrderMealSchedule : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public DateOnly MealDate { get; set; }
    public MealType MealType { get; set; }
    public TimeOnly? MealStartTime { get; set; }
    public TimeOnly? MealEndTime { get; set; }
    public int ExpectedGuests { get; set; }

    public Guid? MenuPackageId { get; set; }
    public MenuPackage? MenuPackage { get; set; }

    public decimal RatePerPerson { get; set; }
    public FoodType FoodTypePreference { get; set; } = FoodType.Vegetarian;
    public bool RequiresJainFood { get; set; }
    public bool RequiresFastingFood { get; set; }
    public string? SpecialFoodInstructions { get; set; }
    public string? AdditionalFoodItemsText { get; set; }
    public string? ServiceRequirements { get; set; }

    public ICollection<OrderMenuItem> SelectedFoodItems { get; set; } = new List<OrderMenuItem>();
}

public class OrderMenuItem
{
    public Guid OrderMealScheduleId { get; set; }
    public OrderMealSchedule OrderMealSchedule { get; set; } = null!;

    public Guid FoodItemId { get; set; }
    public FoodItem FoodItem { get; set; } = null!;

    public string? Notes { get; set; }
}

public class OrderAdditionalService : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public string ServiceName { get; set; } = string.Empty;
    public string? Details { get; set; }
}

public class OrderStatusHistory : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public OrderStatus? PreviousStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    public string? Remarks { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}
