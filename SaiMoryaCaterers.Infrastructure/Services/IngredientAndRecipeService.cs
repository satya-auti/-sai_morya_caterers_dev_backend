using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Kirana;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class IngredientService : IIngredientService
{
    private readonly IApplicationDbContext _dbContext;

    public IngredientService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<IngredientDto>> GetAllAsync(IngredientQueryRequest query, CancellationToken cancellationToken = default)
    {
        var iQuery = _dbContext.Ingredients.AsNoTracking().AsQueryable();

        if (query.Category.HasValue)
        {
            iQuery = iQuery.Where(x => x.Category == query.Category.Value);
        }

        if (query.LowStockOnly)
        {
            iQuery = iQuery.Where(x => x.AvailableStockQuantity <= x.MinimumStockLevel);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            iQuery = iQuery.Where(x =>
                x.Name.ToLower().Contains(term) ||
                (x.MarathiName != null && x.MarathiName.Contains(term)));
        }

        iQuery = iQuery.OrderBy(x => x.Category).ThenBy(x => x.Name);

        var totalCount = await iQuery.CountAsync(cancellationToken);
        var items = await iQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new IngredientDto(
                x.Id,
                x.Name,
                x.MarathiName,
                x.Category,
                x.BaseUnit,
                x.PurchaseUnit,
                x.UnitConversionFactor,
                x.DefaultPurchaseRate,
                x.DefaultSupplierName,
                x.MinimumStockLevel,
                x.AvailableStockQuantity,
                x.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<IngredientDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    public async Task<IngredientDto> CreateAsync(SaveIngredientRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (await _dbContext.Ingredients.AnyAsync(x => x.Name.ToLower() == name.ToLower(), cancellationToken))
        {
            throw new BusinessRuleException($"Ingredient '{name}' already exists.");
        }

        var entity = new Ingredient
        {
            Name = name,
            MarathiName = request.MarathiName?.Trim(),
            Category = request.Category,
            BaseUnit = request.BaseUnit,
            PurchaseUnit = request.PurchaseUnit,
            UnitConversionFactor = request.UnitConversionFactor <= 0 ? 1m : request.UnitConversionFactor,
            DefaultPurchaseRate = request.DefaultPurchaseRate,
            DefaultSupplierName = request.DefaultSupplierName?.Trim(),
            MinimumStockLevel = request.MinimumStockLevel,
            AvailableStockQuantity = request.AvailableStockQuantity,
            IsActive = request.IsActive
        };

        await _dbContext.Ingredients.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new IngredientDto(
            entity.Id, entity.Name, entity.MarathiName, entity.Category,
            entity.BaseUnit, entity.PurchaseUnit, entity.UnitConversionFactor,
            entity.DefaultPurchaseRate, entity.DefaultSupplierName,
            entity.MinimumStockLevel, entity.AvailableStockQuantity, entity.IsActive);
    }

    public async Task<IngredientDto> UpdateAsync(Guid id, SaveIngredientRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.Ingredients.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Ingredient), id);

        entity.Name = request.Name.Trim();
        entity.MarathiName = request.MarathiName?.Trim();
        entity.Category = request.Category;
        entity.BaseUnit = request.BaseUnit;
        entity.PurchaseUnit = request.PurchaseUnit;
        entity.UnitConversionFactor = request.UnitConversionFactor <= 0 ? 1m : request.UnitConversionFactor;
        entity.DefaultPurchaseRate = request.DefaultPurchaseRate;
        entity.DefaultSupplierName = request.DefaultSupplierName?.Trim();
        entity.MinimumStockLevel = request.MinimumStockLevel;
        entity.AvailableStockQuantity = request.AvailableStockQuantity;
        entity.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new IngredientDto(
            entity.Id, entity.Name, entity.MarathiName, entity.Category,
            entity.BaseUnit, entity.PurchaseUnit, entity.UnitConversionFactor,
            entity.DefaultPurchaseRate, entity.DefaultSupplierName,
            entity.MinimumStockLevel, entity.AvailableStockQuantity, entity.IsActive);
    }
}

public sealed class RecipeService : IRecipeService
{
    private readonly IApplicationDbContext _dbContext;

    public RecipeService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<RecipeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var recipes = await _dbContext.Recipes
            .Include(r => r.FoodItem)
            .Include(r => r.Ingredients).ThenInclude(ri => ri.Ingredient)
            .AsNoTracking()
            .OrderBy(r => r.FoodItem.Name)
            .ToListAsync(cancellationToken);

        return recipes.Select(MapRecipe).ToList();
    }

    public async Task<RecipeDto?> GetByFoodItemIdAsync(Guid foodItemId, CancellationToken cancellationToken = default)
    {
        var recipe = await _dbContext.Recipes
            .Include(r => r.FoodItem)
            .Include(r => r.Ingredients).ThenInclude(ri => ri.Ingredient)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.FoodItemId == foodItemId, cancellationToken);

        return recipe is null ? null : MapRecipe(recipe);
    }

    public async Task<RecipeDto> SaveRecipeAsync(SaveRecipeRequest request, CancellationToken cancellationToken = default)
    {
        if (request.StandardServingCount <= 0)
        {
            throw new BusinessRuleException("Standard serving count must be greater than zero.");
        }

        var foodItemExists = await _dbContext.FoodItems.AnyAsync(f => f.Id == request.FoodItemId, cancellationToken);
        if (!foodItemExists)
        {
            throw new NotFoundException(nameof(FoodItem), request.FoodItemId);
        }

        var recipe = await _dbContext.Recipes
            .Include(r => r.Ingredients)
            .FirstOrDefaultAsync(r => r.FoodItemId == request.FoodItemId, cancellationToken);

        if (recipe is null)
        {
            recipe = new Recipe
            {
                FoodItemId = request.FoodItemId,
                StandardServingCount = request.StandardServingCount,
                PreparationNotes = request.PreparationNotes?.Trim()
            };
            await _dbContext.Recipes.AddAsync(recipe, cancellationToken);
        }
        else
        {
            recipe.StandardServingCount = request.StandardServingCount;
            recipe.PreparationNotes = request.PreparationNotes?.Trim();
            recipe.Ingredients.Clear();
        }

        foreach (var ing in request.Ingredients)
        {
            recipe.Ingredients.Add(new RecipeIngredient
            {
                RecipeId = recipe.Id,
                IngredientId = ing.IngredientId,
                RequiredQuantity = ing.RequiredQuantity,
                Unit = ing.Unit,
                WastagePercentage = ing.WastagePercentage,
                Notes = ing.Notes?.Trim()
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByFoodItemIdAsync(request.FoodItemId, cancellationToken))!;
    }

    private static RecipeDto MapRecipe(Recipe r) =>
        new(
            r.Id,
            r.FoodItemId,
            r.FoodItem.Name,
            r.FoodItem.MarathiName,
            r.StandardServingCount,
            r.PreparationNotes,
            r.Ingredients.Select(ri => new RecipeIngredientDto(
                ri.Id,
                ri.IngredientId,
                ri.Ingredient.Name,
                ri.Ingredient.MarathiName,
                ri.RequiredQuantity,
                ri.Unit,
                ri.WastagePercentage,
                ri.Notes)).ToList());
}
