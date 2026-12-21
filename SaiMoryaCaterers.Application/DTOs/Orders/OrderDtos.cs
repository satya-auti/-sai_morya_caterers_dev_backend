using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Application.DTOs.Orders;

public sealed class OrderQueryRequest : PagedRequest
{
    public OrderStatus? Status { get; set; }
    public string? Classification { get; set; } // tentative, confirmed, upcoming, active, completed, cancelled
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed record UpdateOrderStatusRequest(
    OrderStatus NewStatus,
    string? Remarks,
    string? CancellationReason);

public sealed record CustomerOptionDto(
    Guid CustomerProfileId,
    string CustomerCode,
    string FullName,
    string PrimaryMobile);

public sealed record CreateManualOrderMealRequest(
    DateOnly MealDate,
    MealType MealType,
    int ExpectedGuests,
    Guid? MenuPackageId,
    decimal RatePerPerson,
    FoodType FoodTypePreference,
    IReadOnlyList<Guid> SelectedFoodItemIds);

public sealed record CreateManualOrderRequest(
    Guid CustomerId,
    string FunctionName,
    Guid FunctionTypeId,
    DateOnly FunctionStartDate,
    DateOnly FunctionEndDate,
    string VenueName,
    string VenueAddress,
    string VillageOrCity,
    string Taluka,
    string District,
    string State,
    string PinCode,
    string ContactPersonName,
    string ContactMobile,
    int ExpectedTotalGuests,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal RequiredAdvanceAmount,
    OrderStatus InitialStatus,
    IReadOnlyList<CreateManualOrderMealRequest> MealSchedules);

public sealed record OrderListItemDto(
    Guid Id,
    string OrderNumber,
    string CustomerName,
    string CustomerMobile,
    string FunctionName,
    string FunctionTypeName,
    DateOnly FunctionStartDate,
    DateOnly FunctionEndDate,
    string VillageOrCity,
    int ExpectedTotalGuests,
    decimal TotalAmount,
    OrderStatus OrderStatus,
    OrderPaymentStatus PaymentStatus);

public sealed record OrderStatusHistoryDto(
    OrderStatus? PreviousStatus,
    OrderStatus NewStatus,
    string? Remarks,
    DateTime ChangedAtUtc);

public sealed record OrderMealDto(
    Guid Id,
    DateOnly MealDate,
    MealType MealType,
    int ExpectedGuests,
    string? MenuPackageName,
    decimal RatePerPerson,
    FoodType FoodTypePreference,
    bool RequiresJainFood,
    bool RequiresFastingFood,
    string? SpecialFoodInstructions,
    IReadOnlyList<string> SelectedFoodItemNames);

public sealed record OrderDetailDto(
    Guid Id,
    string OrderNumber,
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    string CustomerMobile,
    string CustomerEmail,
    string FunctionName,
    string FunctionTypeName,
    DateOnly FunctionStartDate,
    DateOnly FunctionEndDate,
    string VenueName,
    string VenueAddress,
    string VillageOrCity,
    string District,
    string PinCode,
    string? GoogleMapsLink,
    string ContactPersonName,
    string ContactMobile,
    int ExpectedTotalGuests,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal RequiredAdvanceAmount,
    OrderStatus OrderStatus,
    OrderPaymentStatus PaymentStatus,
    string? SpecialRequirements,
    string? OperationalNotes,
    string? CancellationReason,
    IReadOnlyList<OrderMealDto> MealSchedules,
    IReadOnlyList<string> AdditionalServices,
    IReadOnlyList<OrderStatusHistoryDto> StatusHistory);
