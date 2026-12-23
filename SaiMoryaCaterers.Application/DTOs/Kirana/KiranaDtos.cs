using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Application.DTOs.Kirana;

public sealed class IngredientQueryRequest : PagedRequest
{
    public IngredientCategory? Category { get; set; }
    public bool LowStockOnly { get; set; }
}

public sealed record IngredientDto(
    Guid Id,
    string Name,
    string? MarathiName,
    IngredientCategory Category,
    MeasurementUnitType BaseUnit,
    MeasurementUnitType PurchaseUnit,
    decimal UnitConversionFactor,
    decimal DefaultPurchaseRate,
    string? DefaultSupplierName,
    decimal MinimumStockLevel,
    decimal AvailableStockQuantity,
    bool IsActive);

public sealed record SaveIngredientRequest(
    string Name,
    string? MarathiName,
    IngredientCategory Category,
    MeasurementUnitType BaseUnit,
    MeasurementUnitType PurchaseUnit,
    decimal UnitConversionFactor,
    decimal DefaultPurchaseRate,
    string? DefaultSupplierName,
    decimal MinimumStockLevel,
    decimal AvailableStockQuantity,
    bool IsActive);

public sealed record RecipeIngredientDto(
    Guid Id,
    Guid IngredientId,
    string IngredientName,
    string? MarathiName,
    decimal RequiredQuantity,
    MeasurementUnitType Unit,
    decimal WastagePercentage,
    string? Notes);

public sealed record RecipeDto(
    Guid Id,
    Guid FoodItemId,
    string FoodItemName,
    string? FoodItemMarathiName,
    string RecipeName,
    int StandardServingCount,
    string? PreparationNotes,
    bool IsDefault,
    bool IsActive,
    IReadOnlyList<RecipeIngredientDto> Ingredients);

public sealed record SaveRecipeIngredientRequest(
    Guid IngredientId,
    decimal RequiredQuantity,
    MeasurementUnitType Unit,
    decimal WastagePercentage,
    string? Notes);

public sealed record SaveRecipeRequest(
    Guid? RecipeId,
    Guid FoodItemId,
    string RecipeName,
    int StandardServingCount,
    string? PreparationNotes,
    bool IsDefault,
    bool IsActive,
    IReadOnlyList<SaveRecipeIngredientRequest> Ingredients);

public sealed record RecipeVariantSummaryDto(
    Guid RecipeId,
    string RecipeName,
    bool IsDefault);

public sealed record OrderDishRecipeOptionDto(
    Guid FoodItemId,
    string FoodItemName,
    string? MarathiName,
    IReadOnlyList<RecipeVariantSummaryDto> Variants);

public sealed record GenerateKiranaRequest(
    bool ForceOverwrite = false,
    Dictionary<Guid, Guid>? SelectedRecipes = null);

public sealed record KiranaListItemDto(
    Guid Id,
    Guid IngredientId,
    string IngredientName,
    string? MarathiName,
    IngredientCategory Category,
    decimal CalculatedQuantity,
    decimal AdditionalQuantity,
    decimal FinalRequiredQuantity,
    decimal AvailableStock,
    decimal PurchaseQuantity,
    MeasurementUnitType Unit,
    decimal EstimatedUnitRate,
    decimal ActualUnitRate,
    decimal EstimatedTotalAmount,
    decimal ActualTotalAmount,
    KiranaPurchaseStatus PurchaseStatus,
    string? SupplierName,
    string? Remarks,
    bool IsManuallyModified);

public sealed record KiranaListDetailDto(
    Guid Id,
    Guid OrderId,
    string OrderNumber,
    string FunctionName,
    DateOnly FunctionStartDate,
    string VenueLocation,
    string CustomerName,
    int ExpectedTotalGuests,
    int VersionNumber,
    bool IsLocked,
    decimal TotalEstimatedCost,
    decimal TotalActualCost,
    DateTime GeneratedAtUtc,
    IReadOnlyList<KiranaListItemDto> Items);

public sealed record UpdateKiranaItemRequest(
    decimal AdditionalQuantity,
    decimal EstimatedUnitRate,
    decimal ActualUnitRate,
    KiranaPurchaseStatus PurchaseStatus,
    string? SupplierName,
    string? Remarks);

public sealed record AddManualKiranaItemRequest(
    Guid IngredientId,
    decimal AdditionalQuantity,
    decimal EstimatedUnitRate,
    string? SupplierName,
    string? Remarks);

public sealed record CustomerKiranaMealMenuDto(
    DateOnly MealDate,
    MealType MealType,
    int ExpectedGuests,
    IReadOnlyList<string> MenuItems);

public sealed record CustomerKiranaItemDto(
    string IngredientName,
    string? MarathiName,
    decimal Quantity,
    MeasurementUnitType Unit);

public sealed record CustomerKiranaExportDto(
    string OrderNumber,
    string FunctionName,
    DateOnly FunctionStartDate,
    DateOnly FunctionEndDate,
    int ExpectedTotalGuests,
    string CustomerName,
    string CustomerMobile,
    string EventAddress,
    string CatererName,
    string CatererMobile,
    IReadOnlyList<CustomerKiranaMealMenuDto> MealMenus,
    IReadOnlyList<CustomerKiranaItemDto> Items);
