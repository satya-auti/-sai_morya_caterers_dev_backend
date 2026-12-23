using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Kirana;

namespace SaiMoryaCaterers.Application.Common.Interfaces;

public interface IIngredientService
{
    Task<PagedResult<IngredientDto>> GetAllAsync(IngredientQueryRequest query, CancellationToken cancellationToken = default);
    Task<IngredientDto> CreateAsync(SaveIngredientRequest request, CancellationToken cancellationToken = default);
    Task<IngredientDto> UpdateAsync(Guid id, SaveIngredientRequest request, CancellationToken cancellationToken = default);
}

public interface IRecipeService
{
    Task<IReadOnlyList<RecipeDto>> GetAllAsync(bool includeInactive = true, CancellationToken cancellationToken = default);
    Task<RecipeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<RecipeDto> SaveRecipeAsync(SaveRecipeRequest request, CancellationToken cancellationToken = default);
    Task<RecipeDto> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
}

public interface IKiranaService
{
    Task<KiranaListDetailDto?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderDishRecipeOptionDto>> GetOrderRecipeOptionsAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<KiranaListDetailDto> GenerateForOrderAsync(Guid orderId, Guid userId, bool forceOverwrite = false, Dictionary<Guid, Guid>? selectedRecipes = null, CancellationToken cancellationToken = default);
    Task<KiranaListDetailDto> UpdateItemAsync(Guid kiranaListId, Guid itemId, Guid userId, UpdateKiranaItemRequest request, CancellationToken cancellationToken = default);
    Task<KiranaListDetailDto> AddManualItemAsync(Guid kiranaListId, Guid userId, AddManualKiranaItemRequest request, CancellationToken cancellationToken = default);
    Task<KiranaListDetailDto> SetLockAsync(Guid kiranaListId, bool isLocked, CancellationToken cancellationToken = default);
    Task<CustomerKiranaExportDto> GetCustomerKiranaExportAsync(Guid orderId, CancellationToken cancellationToken = default);
}

public interface IExcelExportService
{
    byte[] GenerateKiranaExcel(KiranaListDetailDto kirana, bool includeFinancials);
}
