using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Application.DTOs.Inquiries;

public sealed class InquiryQueryRequest : PagedRequest
{
    public InquiryStatus? Status { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed record InquiryMealScheduleRequest(
    DateOnly MealDate,
    MealType MealType,
    TimeOnly? MealStartTime,
    TimeOnly? MealEndTime,
    int ExpectedGuests,
    Guid? MenuPackageId,
    FoodType FoodTypePreference,
    bool RequiresJainFood,
    bool RequiresFastingFood,
    string? SpecialFoodInstructions,
    string? AdditionalFoodItemsText,
    string? ServiceRequirements,
    IReadOnlyList<Guid> SelectedFoodItemIds);

public sealed record InquiryAdditionalServiceRequest(
    string ServiceName,
    string? Details);

public sealed record CreateInquiryRequest(
    string FunctionName,
    Guid FunctionTypeId,
    DateOnly FunctionStartDate,
    DateOnly FunctionEndDate,
    TimeOnly? FunctionStartTime,
    TimeOnly? FunctionEndTime,
    string VenueName,
    string VenueAddress,
    string VillageOrCity,
    string Taluka,
    string District,
    string State,
    string PinCode,
    string? GoogleMapsLink,
    string ContactPersonName,
    string ContactMobile,
    string? AlternateContactNumber,
    int ExpectedTotalGuests,
    string? SpecialRequirements,
    string? AdditionalNotes,
    IReadOnlyList<InquiryMealScheduleRequest> MealSchedules,
    IReadOnlyList<InquiryAdditionalServiceRequest> AdditionalServices);

public sealed record UpdateInquiryStatusRequest(
    InquiryStatus Status,
    string? InternalNotes);

public sealed record InquiryListItemDto(
    Guid Id,
    string InquiryNumber,
    string CustomerName,
    string CustomerMobile,
    string FunctionName,
    string FunctionTypeName,
    DateOnly FunctionStartDate,
    DateOnly FunctionEndDate,
    string VillageOrCity,
    int ExpectedTotalGuests,
    int MealCount,
    InquiryStatus Status,
    DateTime CreatedAtUtc);

public sealed record InquiryMealFoodItemDto(
    Guid FoodItemId,
    string Name,
    string? MarathiName,
    FoodType FoodType);

public sealed record InquiryMealScheduleDto(
    Guid Id,
    DateOnly MealDate,
    MealType MealType,
    TimeOnly? MealStartTime,
    TimeOnly? MealEndTime,
    int ExpectedGuests,
    Guid? MenuPackageId,
    string? MenuPackageName,
    FoodType FoodTypePreference,
    bool RequiresJainFood,
    bool RequiresFastingFood,
    string? SpecialFoodInstructions,
    string? AdditionalFoodItemsText,
    string? ServiceRequirements,
    IReadOnlyList<InquiryMealFoodItemDto> SelectedFoodItems);

public sealed record InquiryDetailDto(
    Guid Id,
    string InquiryNumber,
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    string CustomerEmail,
    string CustomerMobile,
    string FunctionName,
    Guid FunctionTypeId,
    string FunctionTypeName,
    DateOnly FunctionStartDate,
    DateOnly FunctionEndDate,
    TimeOnly? FunctionStartTime,
    TimeOnly? FunctionEndTime,
    string VenueName,
    string VenueAddress,
    string VillageOrCity,
    string Taluka,
    string District,
    string State,
    string PinCode,
    string? GoogleMapsLink,
    string ContactPersonName,
    string ContactMobile,
    string? AlternateContactNumber,
    int ExpectedTotalGuests,
    string? SpecialRequirements,
    string? AdditionalNotes,
    string? InternalNotes,
    InquiryStatus Status,
    DateTime CreatedAtUtc,
    IReadOnlyList<InquiryMealScheduleDto> MealSchedules,
    IReadOnlyList<InquiryAdditionalServiceRequest> AdditionalServices);
