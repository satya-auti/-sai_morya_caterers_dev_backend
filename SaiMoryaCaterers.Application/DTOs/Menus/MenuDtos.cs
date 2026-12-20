using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Application.DTOs.Menus;

public sealed record FunctionTypeDto(
    Guid Id,
    string Name,
    string? Description,
    int DisplayOrder,
    bool IsActive);

public sealed record SaveFunctionTypeRequest(
    string Name,
    string? Description,
    int DisplayOrder,
    bool IsActive);

public sealed record MenuCategoryDto(
    Guid Id,
    string Name,
    string? Description,
    int DisplayOrder,
    bool IsActive);

public sealed record SaveMenuCategoryRequest(
    string Name,
    string? Description,
    int DisplayOrder,
    bool IsActive);

public sealed class FoodItemQueryRequest : PagedRequest
{
    public Guid? CategoryId { get; set; }
    public FoodType? FoodType { get; set; }
    public bool ActiveOnly { get; set; }
}

public sealed record FoodItemDto(
    Guid Id,
    string Name,
    string? MarathiName,
    Guid MenuCategoryId,
    string MenuCategoryName,
    string? Description,
    FoodType FoodType,
    string SuitableMealTypes,
    string? PreparationNotes,
    string? ImageUrl,
    bool IsActive);

public sealed record SaveFoodItemRequest(
    string Name,
    string? MarathiName,
    Guid MenuCategoryId,
    string? Description,
    FoodType FoodType,
    string SuitableMealTypes,
    string? PreparationNotes,
    string? ImageUrl,
    bool IsActive);

public sealed record PackageFoodItemDto(
    Guid FoodItemId,
    string Name,
    string? MarathiName,
    FoodType FoodType,
    int DisplayOrder);

public sealed record MenuPackageDto(
    Guid Id,
    string Name,
    string? Description,
    string PackageCategory,
    Guid? FunctionTypeId,
    string? FunctionTypeName,
    decimal PricePerPerson,
    int MinGuestCount,
    int? MaxGuestCount,
    decimal AdditionalCharges,
    string? ImageUrl,
    bool IsActive,
    IReadOnlyList<PackageFoodItemDto> Items);

public sealed record SaveMenuPackageRequest(
    string Name,
    string? Description,
    string PackageCategory,
    Guid? FunctionTypeId,
    decimal PricePerPerson,
    int MinGuestCount,
    int? MaxGuestCount,
    decimal AdditionalCharges,
    string? ImageUrl,
    bool IsActive,
    IReadOnlyList<Guid> FoodItemIds);
