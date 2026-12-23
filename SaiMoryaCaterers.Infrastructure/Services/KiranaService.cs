using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Kirana;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class KiranaService : IKiranaService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeService _dateTimeService;
    private readonly IConfiguration? _configuration;

    public KiranaService(IApplicationDbContext dbContext, IDateTimeService dateTimeService, IConfiguration? configuration = null)
    {
        _dbContext = dbContext;
        _dateTimeService = dateTimeService;
        _configuration = configuration;
    }

    public async Task<KiranaListDetailDto?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var kirana = await _dbContext.KiranaLists
            .Include(k => k.Order).ThenInclude(o => o.Customer).ThenInclude(c => c.User)
            .Include(k => k.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.OrderId == orderId, cancellationToken);

        return kirana is null ? null : MapKirana(kirana);
    }

    public async Task<IReadOnlyList<OrderDishRecipeOptionDto>> GetOrderRecipeOptionsAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.MealSchedules).ThenInclude(m => m.SelectedFoodItems).ThenInclude(sf => sf.FoodItem)
            .Include(o => o.MealSchedules).ThenInclude(m => m.MenuPackage).ThenInclude(p => p!.PackageItems).ThenInclude(pi => pi.FoodItem)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        var dishMap = new Dictionary<Guid, FoodItem>();
        foreach (var meal in order.MealSchedules)
        {
            foreach (var sf in meal.SelectedFoodItems)
            {
                dishMap.TryAdd(sf.FoodItemId, sf.FoodItem);
            }
            if (meal.MenuPackage is not null)
            {
                foreach (var pi in meal.MenuPackage.PackageItems)
                {
                    dishMap.TryAdd(pi.FoodItemId, pi.FoodItem);
                }
            }
        }

        var dishIds = dishMap.Keys.ToList();
        var recipes = await _dbContext.Recipes
            .AsNoTracking()
            .Where(r => r.IsActive && dishIds.Contains(r.FoodItemId))
            .OrderByDescending(r => r.IsDefault)
            .ThenBy(r => r.RecipeName)
            .ToListAsync(cancellationToken);

        return dishMap.Values
            .OrderBy(f => f.Name)
            .Select(f => new OrderDishRecipeOptionDto(
                f.Id,
                f.Name,
                f.MarathiName,
                recipes
                    .Where(r => r.FoodItemId == f.Id)
                    .Select(r => new RecipeVariantSummaryDto(r.Id, r.RecipeName, r.IsDefault))
                    .ToList()))
            .ToList();
    }

    public async Task<KiranaListDetailDto> GenerateForOrderAsync(
        Guid orderId,
        Guid userId,
        bool forceOverwrite = false,
        Dictionary<Guid, Guid>? selectedRecipes = null,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Customer).ThenInclude(c => c.User)
            .Include(o => o.MealSchedules).ThenInclude(m => m.SelectedFoodItems)
            .Include(o => o.MealSchedules).ThenInclude(m => m.MenuPackage).ThenInclude(p => p!.PackageItems)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (order.MealSchedules.Count == 0)
        {
            throw new BusinessRuleException("Order has no meal schedules to generate a Kirana list from.");
        }

        var existingList = await _dbContext.KiranaLists
            .Include(k => k.Items)
            .Include(k => k.Versions)
            .FirstOrDefaultAsync(k => k.OrderId == orderId, cancellationToken);

        if (existingList is not null)
        {
            if (existingList.IsLocked)
            {
                throw new BusinessRuleException("This Kirana list is locked. Unlock it before regenerating.");
            }

            if (!forceOverwrite && existingList.Items.Any(i => i.IsManuallyModified))
            {
                throw new BusinessRuleException("This Kirana list has manually modified items. Confirm overwrite to regenerate.");
            }
        }

        var activeRecipes = await _dbContext.Recipes
            .Include(r => r.Ingredients).ThenInclude(ri => ri.Ingredient)
            .Where(r => r.IsActive)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        // Combine ingredient quantities across all meals and dishes in BaseUnit
        var aggregated = new Dictionary<Guid, (Ingredient Ingredient, decimal BaseQuantity)>();

        foreach (var meal in order.MealSchedules)
        {
            var dishIds = new HashSet<Guid>(meal.SelectedFoodItems.Select(sf => sf.FoodItemId));
            if (meal.MenuPackage is not null)
            {
                foreach (var pi in meal.MenuPackage.PackageItems)
                {
                    dishIds.Add(pi.FoodItemId);
                }
            }

            foreach (var foodItemId in dishIds)
            {
                Recipe? recipe = null;
                if (selectedRecipes is not null && selectedRecipes.TryGetValue(foodItemId, out var chosenRecipeId))
                {
                    recipe = activeRecipes.FirstOrDefault(r => r.Id == chosenRecipeId && r.FoodItemId == foodItemId);
                }
                recipe ??= activeRecipes
                    .Where(r => r.FoodItemId == foodItemId)
                    .OrderByDescending(r => r.IsDefault)
                    .FirstOrDefault();

                if (recipe is null)
                {
                    continue;
                }

                foreach (var ri in recipe.Ingredients)
                {
                    var baseQty = (meal.ExpectedGuests / (decimal)recipe.StandardServingCount) * ri.RequiredQuantity;
                    var withWastage = baseQty * (1m + (ri.WastagePercentage / 100m));
                    var normalizedQty = ConvertToTargetUnit(withWastage, ri.Unit, ri.Ingredient.BaseUnit);

                    if (aggregated.TryGetValue(ri.IngredientId, out var current))
                    {
                        aggregated[ri.IngredientId] = (current.Ingredient, current.BaseQuantity + normalizedQty);
                    }
                    else
                    {
                        aggregated[ri.IngredientId] = (ri.Ingredient, normalizedQty);
                    }
                }
            }
        }

        if (aggregated.Count == 0)
        {
            throw new BusinessRuleException("None of the selected dishes in this order have configured recipes.");
        }

        var now = _dateTimeService.UtcNow;
        if (existingList is null)
        {
            existingList = new KiranaList
            {
                OrderId = order.Id,
                VersionNumber = 1,
                GeneratedAtUtc = now
            };
            await _dbContext.KiranaLists.AddAsync(existingList, cancellationToken);
        }
        else
        {
            existingList.VersionNumber++;
            existingList.GeneratedAtUtc = now;
            existingList.Items.Clear();
        }

        foreach (var entry in aggregated.Values.OrderBy(v => v.Ingredient.Category).ThenBy(v => v.Ingredient.Name))
        {
            var ing = entry.Ingredient;
            var calcQty = Math.Round(entry.BaseQuantity, 3);
            var purchaseQty = Math.Max(0m, calcQty - ing.AvailableStockQuantity);
            var estTotal = Math.Round(purchaseQty * ing.DefaultPurchaseRate, 2);

            existingList.Items.Add(new KiranaListItem
            {
                KiranaListId = existingList.Id,
                IngredientId = ing.Id,
                IngredientName = ing.Name,
                MarathiName = ing.MarathiName,
                Category = ing.Category,
                CalculatedQuantity = calcQty,
                AdditionalQuantity = 0m,
                FinalRequiredQuantity = calcQty,
                AvailableStock = ing.AvailableStockQuantity,
                PurchaseQuantity = purchaseQty,
                Unit = ing.BaseUnit,
                EstimatedUnitRate = ing.DefaultPurchaseRate,
                ActualUnitRate = ing.DefaultPurchaseRate,
                EstimatedTotalAmount = estTotal,
                ActualTotalAmount = estTotal,
                PurchaseStatus = purchaseQty == 0m ? KiranaPurchaseStatus.Purchased : KiranaPurchaseStatus.Pending,
                SupplierName = ing.DefaultSupplierName
            });
        }

        RecalculateListTotals(existingList);

        var snapshot = JsonSerializer.Serialize(existingList.Items.Select(i => new
        {
            i.IngredientName,
            i.CalculatedQuantity,
            i.FinalRequiredQuantity,
            i.PurchaseQuantity,
            i.EstimatedTotalAmount
        }));

        existingList.Versions.Add(new KiranaListVersion
        {
            KiranaListId = existingList.Id,
            VersionNumber = existingList.VersionNumber,
            SnapshotJson = snapshot,
            Notes = existingList.VersionNumber == 1 ? "Initial automatic generation" : "Regenerated from order menu",
            CreatedByUserId = userId,
            CreatedAtUtc = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByOrderIdAsync(orderId, cancellationToken))!;
    }

    public async Task<KiranaListDetailDto> UpdateItemAsync(
        Guid kiranaListId,
        Guid itemId,
        Guid userId,
        UpdateKiranaItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var kirana = await _dbContext.KiranaLists
            .Include(k => k.Items)
            .FirstOrDefaultAsync(k => k.Id == kiranaListId, cancellationToken)
            ?? throw new NotFoundException(nameof(KiranaList), kiranaListId);

        if (kirana.IsLocked)
        {
            throw new BusinessRuleException("Kirana list is locked and cannot be modified.");
        }

        var item = kirana.Items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException(nameof(KiranaListItem), itemId);

        item.AdditionalQuantity = request.AdditionalQuantity;
        item.FinalRequiredQuantity = Math.Max(0m, item.CalculatedQuantity + request.AdditionalQuantity);
        item.PurchaseQuantity = Math.Max(0m, item.FinalRequiredQuantity - item.AvailableStock);
        item.EstimatedUnitRate = request.EstimatedUnitRate;
        item.ActualUnitRate = request.ActualUnitRate;
        item.EstimatedTotalAmount = Math.Round(item.PurchaseQuantity * item.EstimatedUnitRate, 2);
        item.ActualTotalAmount = Math.Round(item.PurchaseQuantity * item.ActualUnitRate, 2);
        item.PurchaseStatus = request.PurchaseStatus;
        item.SupplierName = request.SupplierName?.Trim();
        item.Remarks = request.Remarks?.Trim();
        item.IsManuallyModified = true;
        item.ModifiedByUserId = userId;
        item.ModifiedAtUtc = _dateTimeService.UtcNow;

        RecalculateListTotals(kirana);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetByOrderIdAsync(kirana.OrderId, cancellationToken))!;
    }

    public async Task<KiranaListDetailDto> AddManualItemAsync(
        Guid kiranaListId,
        Guid userId,
        AddManualKiranaItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var kirana = await _dbContext.KiranaLists
            .Include(k => k.Items)
            .FirstOrDefaultAsync(k => k.Id == kiranaListId, cancellationToken)
            ?? throw new NotFoundException(nameof(KiranaList), kiranaListId);

        if (kirana.IsLocked)
        {
            throw new BusinessRuleException("Kirana list is locked and cannot be modified.");
        }

        var ing = await _dbContext.Ingredients.FirstOrDefaultAsync(i => i.Id == request.IngredientId, cancellationToken)
            ?? throw new NotFoundException(nameof(Ingredient), request.IngredientId);

        if (kirana.Items.Any(i => i.IngredientId == ing.Id))
        {
            throw new BusinessRuleException("This ingredient is already in the Kirana list.");
        }

        var qty = Math.Max(0m, request.AdditionalQuantity);
        var purchaseQty = Math.Max(0m, qty - ing.AvailableStockQuantity);
        var rate = request.EstimatedUnitRate > 0 ? request.EstimatedUnitRate : ing.DefaultPurchaseRate;
        var total = Math.Round(purchaseQty * rate, 2);

        kirana.Items.Add(new KiranaListItem
        {
            KiranaListId = kirana.Id,
            IngredientId = ing.Id,
            IngredientName = ing.Name,
            MarathiName = ing.MarathiName,
            Category = ing.Category,
            CalculatedQuantity = 0m,
            AdditionalQuantity = qty,
            FinalRequiredQuantity = qty,
            AvailableStock = ing.AvailableStockQuantity,
            PurchaseQuantity = purchaseQty,
            Unit = ing.BaseUnit,
            EstimatedUnitRate = rate,
            ActualUnitRate = rate,
            EstimatedTotalAmount = total,
            ActualTotalAmount = total,
            PurchaseStatus = KiranaPurchaseStatus.Pending,
            SupplierName = request.SupplierName?.Trim() ?? ing.DefaultSupplierName,
            Remarks = request.Remarks?.Trim(),
            IsManuallyModified = true,
            ModifiedByUserId = userId,
            ModifiedAtUtc = _dateTimeService.UtcNow
        });

        RecalculateListTotals(kirana);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetByOrderIdAsync(kirana.OrderId, cancellationToken))!;
    }

    public async Task<KiranaListDetailDto> SetLockAsync(Guid kiranaListId, bool isLocked, CancellationToken cancellationToken = default)
    {
        var kirana = await _dbContext.KiranaLists.FirstOrDefaultAsync(k => k.Id == kiranaListId, cancellationToken)
            ?? throw new NotFoundException(nameof(KiranaList), kiranaListId);

        kirana.IsLocked = isLocked;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByOrderIdAsync(kirana.OrderId, cancellationToken))!;
    }

    public async Task<CustomerKiranaExportDto> GetCustomerKiranaExportAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var kirana = await _dbContext.KiranaLists
            .Include(k => k.Order).ThenInclude(o => o.Customer).ThenInclude(c => c.User)
            .Include(k => k.Order).ThenInclude(o => o.MealSchedules).ThenInclude(m => m.SelectedFoodItems).ThenInclude(sf => sf.FoodItem)
            .Include(k => k.Order).ThenInclude(o => o.MealSchedules).ThenInclude(m => m.MenuPackage).ThenInclude(p => p!.PackageItems).ThenInclude(pi => pi.FoodItem)
            .Include(k => k.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.OrderId == orderId, cancellationToken)
            ?? throw new NotFoundException("KiranaList", orderId);

        var order = kirana.Order;
        var mealMenus = order.MealSchedules
            .OrderBy(m => m.MealDate)
            .ThenBy(m => m.MealType)
            .Select(m =>
            {
                var dishes = new List<string>();
                if (m.MenuPackage is not null)
                {
                    foreach (var pi in m.MenuPackage.PackageItems.OrderBy(x => x.DisplayOrder))
                    {
                        var label = string.IsNullOrWhiteSpace(pi.FoodItem.MarathiName)
                            ? pi.FoodItem.Name
                            : $"{pi.FoodItem.Name} ({pi.FoodItem.MarathiName})";
                        if (!dishes.Contains(label)) dishes.Add(label);
                    }
                }
                foreach (var sf in m.SelectedFoodItems)
                {
                    var label = string.IsNullOrWhiteSpace(sf.FoodItem.MarathiName)
                        ? sf.FoodItem.Name
                        : $"{sf.FoodItem.Name} ({sf.FoodItem.MarathiName})";
                    if (!dishes.Contains(label)) dishes.Add(label);
                }
                if (!string.IsNullOrWhiteSpace(m.AdditionalFoodItemsText))
                {
                    dishes.Add(m.AdditionalFoodItemsText.Trim());
                }

                return new CustomerKiranaMealMenuDto(m.MealDate, m.MealType, m.ExpectedGuests, dishes);
            })
            .ToList();

        var items = kirana.Items
            .Where(i => i.PurchaseStatus != KiranaPurchaseStatus.Cancelled && i.FinalRequiredQuantity > 0)
            .OrderBy(i => i.Category)
            .ThenBy(i => i.IngredientName)
            .Select(i => new CustomerKiranaItemDto(i.IngredientName, i.MarathiName, i.FinalRequiredQuantity, i.Unit))
            .ToList();

        var address = $"{order.VenueName}, {order.VenueAddress}, {order.VillageOrCity}, {order.District} - {order.PinCode}";
        var catererName = _configuration?["Business:Name"] ?? "Sai Morya Caterers";
        var catererPhone = _configuration?["Business:Phone"] ?? "+91 9876543210";

        return new CustomerKiranaExportDto(
            order.OrderNumber,
            order.FunctionName,
            order.FunctionStartDate,
            order.FunctionEndDate,
            order.ExpectedTotalGuests,
            order.Customer.User.FullName,
            order.Customer.User.PrimaryMobile,
            address,
            catererName,
            catererPhone,
            mealMenus,
            items);
    }

    private static void RecalculateListTotals(KiranaList kirana)
    {
        kirana.TotalEstimatedCost = kirana.Items.Sum(i => i.EstimatedTotalAmount);
        kirana.TotalActualCost = kirana.Items.Sum(i => i.ActualTotalAmount);
    }

    private static decimal ConvertToTargetUnit(decimal qty, MeasurementUnitType from, MeasurementUnitType to)
    {
        if (from == to) return qty;
        return (from, to) switch
        {
            (MeasurementUnitType.Gram, MeasurementUnitType.Kilogram) => qty / 1000m,
            (MeasurementUnitType.Kilogram, MeasurementUnitType.Gram) => qty * 1000m,
            (MeasurementUnitType.Milliliter, MeasurementUnitType.Liter) => qty / 1000m,
            (MeasurementUnitType.Liter, MeasurementUnitType.Milliliter) => qty * 1000m,
            (MeasurementUnitType.Piece, MeasurementUnitType.Dozen) => qty / 12m,
            (MeasurementUnitType.Dozen, MeasurementUnitType.Piece) => qty * 12m,
            _ => qty
        };
    }

    private static KiranaListDetailDto MapKirana(KiranaList k) =>
        new(
            k.Id,
            k.OrderId,
            k.Order.OrderNumber,
            k.Order.FunctionName,
            k.Order.FunctionStartDate,
            $"{k.Order.VenueName}, {k.Order.VillageOrCity}",
            k.Order.Customer.User.FullName,
            k.Order.ExpectedTotalGuests,
            k.VersionNumber,
            k.IsLocked,
            k.TotalEstimatedCost,
            k.TotalActualCost,
            k.GeneratedAtUtc,
            k.Items
                .OrderBy(i => i.Category)
                .ThenBy(i => i.IngredientName)
                .Select(i => new KiranaListItemDto(
                    i.Id,
                    i.IngredientId,
                    i.IngredientName,
                    i.MarathiName,
                    i.Category,
                    i.CalculatedQuantity,
                    i.AdditionalQuantity,
                    i.FinalRequiredQuantity,
                    i.AvailableStock,
                    i.PurchaseQuantity,
                    i.Unit,
                    i.EstimatedUnitRate,
                    i.ActualUnitRate,
                    i.EstimatedTotalAmount,
                    i.ActualTotalAmount,
                    i.PurchaseStatus,
                    i.SupplierName,
                    i.Remarks,
                    i.IsManuallyModified))
                .ToList());
}
