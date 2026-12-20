using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Inquiries;
using SaiMoryaCaterers.Application.DTOs.Menus;

namespace SaiMoryaCaterers.Application.Common.Interfaces;

public interface IFunctionTypeService
{
    Task<IReadOnlyList<FunctionTypeDto>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default);
    Task<FunctionTypeDto> CreateAsync(SaveFunctionTypeRequest request, CancellationToken cancellationToken = default);
    Task<FunctionTypeDto> UpdateAsync(Guid id, SaveFunctionTypeRequest request, CancellationToken cancellationToken = default);
}

public interface IMenuService
{
    Task<IReadOnlyList<MenuCategoryDto>> GetCategoriesAsync(bool activeOnly = false, CancellationToken cancellationToken = default);
    Task<MenuCategoryDto> CreateCategoryAsync(SaveMenuCategoryRequest request, CancellationToken cancellationToken = default);
    Task<MenuCategoryDto> UpdateCategoryAsync(Guid id, SaveMenuCategoryRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<FoodItemDto>> GetFoodItemsAsync(FoodItemQueryRequest query, CancellationToken cancellationToken = default);
    Task<FoodItemDto> CreateFoodItemAsync(SaveFoodItemRequest request, CancellationToken cancellationToken = default);
    Task<FoodItemDto> UpdateFoodItemAsync(Guid id, SaveFoodItemRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MenuPackageDto>> GetPackagesAsync(bool activeOnly = false, CancellationToken cancellationToken = default);
    Task<MenuPackageDto> CreatePackageAsync(SaveMenuPackageRequest request, CancellationToken cancellationToken = default);
    Task<MenuPackageDto> UpdatePackageAsync(Guid id, SaveMenuPackageRequest request, CancellationToken cancellationToken = default);
}

public interface IInquiryService
{
    Task<InquiryDetailDto> CreateInquiryAsync(Guid currentUserId, CreateInquiryRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<InquiryListItemDto>> GetInquiriesAsync(Guid currentUserId, bool isStaff, InquiryQueryRequest query, CancellationToken cancellationToken = default);
    Task<InquiryDetailDto> GetInquiryByIdAsync(Guid inquiryId, Guid currentUserId, bool isStaff, CancellationToken cancellationToken = default);
    Task<InquiryDetailDto> UpdateInquiryStatusAsync(Guid inquiryId, UpdateInquiryStatusRequest request, CancellationToken cancellationToken = default);
}
