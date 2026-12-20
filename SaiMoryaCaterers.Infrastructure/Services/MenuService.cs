using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Menus;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class MenuService : IMenuService
{
    private readonly IApplicationDbContext _dbContext;

    public MenuService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<MenuCategoryDto>> GetCategoriesAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.MenuCategories.AsNoTracking().AsQueryable();
        if (activeOnly)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => new MenuCategoryDto(c.Id, c.Name, c.Description, c.DisplayOrder, c.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<MenuCategoryDto> CreateCategoryAsync(SaveMenuCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = new MenuCategory
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };

        await _dbContext.MenuCategories.AddAsync(category, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new MenuCategoryDto(category.Id, category.Name, category.Description, category.DisplayOrder, category.IsActive);
    }

    public async Task<MenuCategoryDto> UpdateCategoryAsync(Guid id, SaveMenuCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.MenuCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MenuCategory), id);

        category.Name = request.Name.Trim();
        category.Description = request.Description?.Trim();
        category.DisplayOrder = request.DisplayOrder;
        category.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new MenuCategoryDto(category.Id, category.Name, category.Description, category.DisplayOrder, category.IsActive);
    }

    public async Task<PagedResult<FoodItemDto>> GetFoodItemsAsync(FoodItemQueryRequest query, CancellationToken cancellationToken = default)
    {
        var itemsQuery = _dbContext.FoodItems
            .Include(f => f.MenuCategory)
            .AsNoTracking()
            .AsQueryable();

        if (query.ActiveOnly)
        {
            itemsQuery = itemsQuery.Where(f => f.IsActive);
        }

        if (query.CategoryId.HasValue)
        {
            itemsQuery = itemsQuery.Where(f => f.MenuCategoryId == query.CategoryId.Value);
        }

        if (query.FoodType.HasValue)
        {
            itemsQuery = itemsQuery.Where(f => f.FoodType == query.FoodType.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            itemsQuery = itemsQuery.Where(f =>
                f.Name.ToLower().Contains(term) ||
                (f.MarathiName != null && f.MarathiName.Contains(term)));
        }

        itemsQuery = query.SortBy?.ToLower() switch
        {
            "category" => query.SortDescending ? itemsQuery.OrderByDescending(f => f.MenuCategory.Name) : itemsQuery.OrderBy(f => f.MenuCategory.Name),
            "foodtype" => query.SortDescending ? itemsQuery.OrderByDescending(f => f.FoodType) : itemsQuery.OrderBy(f => f.FoodType),
            _ => query.SortDescending ? itemsQuery.OrderByDescending(f => f.Name) : itemsQuery.OrderBy(f => f.Name)
        };

        var totalCount = await itemsQuery.CountAsync(cancellationToken);
        var items = await itemsQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(f => new FoodItemDto(
                f.Id,
                f.Name,
                f.MarathiName,
                f.MenuCategoryId,
                f.MenuCategory.Name,
                f.Description,
                f.FoodType,
                f.SuitableMealTypes,
                f.PreparationNotes,
                f.ImageUrl,
                f.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<FoodItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    public async Task<FoodItemDto> CreateFoodItemAsync(SaveFoodItemRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.MenuCategories.FirstOrDefaultAsync(c => c.Id == request.MenuCategoryId, cancellationToken)
            ?? throw new NotFoundException(nameof(MenuCategory), request.MenuCategoryId);

        var item = new FoodItem
        {
            Name = request.Name.Trim(),
            MarathiName = request.MarathiName?.Trim(),
            MenuCategoryId = request.MenuCategoryId,
            Description = request.Description?.Trim(),
            FoodType = request.FoodType,
            SuitableMealTypes = request.SuitableMealTypes.Trim(),
            PreparationNotes = request.PreparationNotes?.Trim(),
            ImageUrl = request.ImageUrl?.Trim(),
            IsActive = request.IsActive
        };

        await _dbContext.FoodItems.AddAsync(item, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new FoodItemDto(
            item.Id,
            item.Name,
            item.MarathiName,
            item.MenuCategoryId,
            category.Name,
            item.Description,
            item.FoodType,
            item.SuitableMealTypes,
            item.PreparationNotes,
            item.ImageUrl,
            item.IsActive);
    }

    public async Task<FoodItemDto> UpdateFoodItemAsync(Guid id, SaveFoodItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = await _dbContext.FoodItems.FirstOrDefaultAsync(f => f.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(FoodItem), id);

        var category = await _dbContext.MenuCategories.FirstOrDefaultAsync(c => c.Id == request.MenuCategoryId, cancellationToken)
            ?? throw new NotFoundException(nameof(MenuCategory), request.MenuCategoryId);

        item.Name = request.Name.Trim();
        item.MarathiName = request.MarathiName?.Trim();
        item.MenuCategoryId = request.MenuCategoryId;
        item.Description = request.Description?.Trim();
        item.FoodType = request.FoodType;
        item.SuitableMealTypes = request.SuitableMealTypes.Trim();
        item.PreparationNotes = request.PreparationNotes?.Trim();
        item.ImageUrl = request.ImageUrl?.Trim();
        item.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new FoodItemDto(
            item.Id,
            item.Name,
            item.MarathiName,
            item.MenuCategoryId,
            category.Name,
            item.Description,
            item.FoodType,
            item.SuitableMealTypes,
            item.PreparationNotes,
            item.ImageUrl,
            item.IsActive);
    }

    public async Task<IReadOnlyList<MenuPackageDto>> GetPackagesAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.MenuPackages
            .Include(p => p.FunctionType)
            .Include(p => p.PackageItems)
            .ThenInclude(pi => pi.FoodItem)
            .AsNoTracking()
            .AsQueryable();

        if (activeOnly)
        {
            query = query.Where(p => p.IsActive);
        }

        var packages = await query.OrderBy(p => p.Name).ToListAsync(cancellationToken);
        return packages.Select(MapPackage).ToList();
    }

    public async Task<MenuPackageDto> CreatePackageAsync(SaveMenuPackageRequest request, CancellationToken cancellationToken = default)
    {
        var package = new MenuPackage
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            PackageCategory = request.PackageCategory.Trim(),
            FunctionTypeId = request.FunctionTypeId,
            PricePerPerson = request.PricePerPerson,
            MinGuestCount = request.MinGuestCount,
            MaxGuestCount = request.MaxGuestCount,
            AdditionalCharges = request.AdditionalCharges,
            ImageUrl = request.ImageUrl?.Trim(),
            IsActive = request.IsActive
        };

        var order = 1;
        foreach (var foodItemId in request.FoodItemIds.Distinct())
        {
            package.PackageItems.Add(new MenuPackageItem
            {
                MenuPackageId = package.Id,
                FoodItemId = foodItemId,
                DisplayOrder = order++
            });
        }

        await _dbContext.MenuPackages.AddAsync(package, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await _dbContext.MenuPackages
            .Include(p => p.FunctionType)
            .Include(p => p.PackageItems).ThenInclude(pi => pi.FoodItem)
            .AsNoTracking()
            .FirstAsync(p => p.Id == package.Id, cancellationToken);

        return MapPackage(created);
    }

    public async Task<MenuPackageDto> UpdatePackageAsync(Guid id, SaveMenuPackageRequest request, CancellationToken cancellationToken = default)
    {
        var package = await _dbContext.MenuPackages
            .Include(p => p.PackageItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MenuPackage), id);

        package.Name = request.Name.Trim();
        package.Description = request.Description?.Trim();
        package.PackageCategory = request.PackageCategory.Trim();
        package.FunctionTypeId = request.FunctionTypeId;
        package.PricePerPerson = request.PricePerPerson;
        package.MinGuestCount = request.MinGuestCount;
        package.MaxGuestCount = request.MaxGuestCount;
        package.AdditionalCharges = request.AdditionalCharges;
        package.ImageUrl = request.ImageUrl?.Trim();
        package.IsActive = request.IsActive;

        package.PackageItems.Clear();
        var order = 1;
        foreach (var foodItemId in request.FoodItemIds.Distinct())
        {
            package.PackageItems.Add(new MenuPackageItem
            {
                MenuPackageId = package.Id,
                FoodItemId = foodItemId,
                DisplayOrder = order++
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await _dbContext.MenuPackages
            .Include(p => p.FunctionType)
            .Include(p => p.PackageItems).ThenInclude(pi => pi.FoodItem)
            .AsNoTracking()
            .FirstAsync(p => p.Id == package.Id, cancellationToken);

        return MapPackage(updated);
    }

    private static MenuPackageDto MapPackage(MenuPackage p) =>
        new(
            p.Id,
            p.Name,
            p.Description,
            p.PackageCategory,
            p.FunctionTypeId,
            p.FunctionType?.Name,
            p.PricePerPerson,
            p.MinGuestCount,
            p.MaxGuestCount,
            p.AdditionalCharges,
            p.ImageUrl,
            p.IsActive,
            p.PackageItems
                .OrderBy(pi => pi.DisplayOrder)
                .Select(pi => new PackageFoodItemDto(
                    pi.FoodItemId,
                    pi.FoodItem.Name,
                    pi.FoodItem.MarathiName,
                    pi.FoodItem.FoodType,
                    pi.DisplayOrder))
                .ToList());
}
