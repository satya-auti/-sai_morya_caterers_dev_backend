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

    public async Task<IReadOnlyList<RecipeDto>> GetAllAsync(bool includeInactive = true, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Recipes
            .Include(r => r.FoodItem)
            .Include(r => r.Ingredients).ThenInclude(ri => ri.Ingredient)
            .AsNoTracking()
            .AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(r => r.IsActive);
        }

        var recipes = await query
            .OrderBy(r => r.FoodItem.Name)
            .ThenByDescending(r => r.IsDefault)
            .ThenBy(r => r.RecipeName)
            .ToListAsync(cancellationToken);

        return recipes.Select(MapRecipe).ToList();
    }

    public async Task<RecipeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var recipe = await _dbContext.Recipes
            .Include(r => r.FoodItem)
            .Include(r => r.Ingredients).ThenInclude(ri => ri.Ingredient)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        return recipe is null ? null : MapRecipe(recipe);
    }

    public async Task<RecipeDto> SaveRecipeAsync(SaveRecipeRequest request, CancellationToken cancellationToken = default)
    {
        if (request.StandardServingCount <= 0)
        {
            throw new BusinessRuleException("Standard serving count must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(request.RecipeName))
        {
            throw new BusinessRuleException("Recipe name is required.");
        }

        var foodItemExists = await _dbContext.FoodItems.AnyAsync(f => f.Id == request.FoodItemId, cancellationToken);
        if (!foodItemExists)
        {
            throw new NotFoundException(nameof(FoodItem), request.FoodItemId);
        }

        Recipe? recipe = null;
        if (request.RecipeId.HasValue)
        {
            recipe = await _dbContext.Recipes
                .Include(r => r.Ingredients)
                .FirstOrDefaultAsync(r => r.Id == request.RecipeId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(Recipe), request.RecipeId.Value);
        }

        if (request.IsDefault)
        {
            var siblings = await _dbContext.Recipes
                .Where(r => r.FoodItemId == request.FoodItemId && (!request.RecipeId.HasValue || r.Id != request.RecipeId.Value))
                .ToListAsync(cancellationToken);
            foreach (var s in siblings)
            {
                s.IsDefault = false;
            }
        }

        if (recipe is null)
        {
            recipe = new Recipe
            {
                FoodItemId = request.FoodItemId,
                RecipeName = request.RecipeName.Trim(),
                StandardServingCount = request.StandardServingCount,
                PreparationNotes = request.PreparationNotes?.Trim(),
                IsDefault = request.IsDefault,
                IsActive = request.IsActive
            };
            await _dbContext.Recipes.AddAsync(recipe, cancellationToken);
        }
        else
        {
            recipe.FoodItemId = request.FoodItemId;
            recipe.RecipeName = request.RecipeName.Trim();
            recipe.StandardServingCount = request.StandardServingCount;
            recipe.PreparationNotes = request.PreparationNotes?.Trim();
            recipe.IsDefault = request.IsDefault;
            recipe.IsActive = request.IsActive;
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
        return (await GetByIdAsync(recipe.Id, cancellationToken))!;
    }

    public async Task<RecipeDto> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var recipe = await _dbContext.Recipes.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(Recipe), id);

        recipe.IsActive = isActive;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(id, cancellationToken))!;
    }

    private static RecipeDto MapRecipe(Recipe r) =>
        new(
            r.Id,
            r.FoodItemId,
            r.FoodItem.Name,
            r.FoodItem.MarathiName,
            r.RecipeName,
            r.StandardServingCount,
            r.PreparationNotes,
            r.IsDefault,
            r.IsActive,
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
