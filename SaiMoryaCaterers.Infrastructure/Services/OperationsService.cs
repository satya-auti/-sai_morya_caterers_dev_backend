using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.DTOs.Operations;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class OperationsService : IOperationsService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeService _dateTimeService;

    public OperationsService(IApplicationDbContext dbContext, IDateTimeService dateTimeService)
    {
        _dbContext = dbContext;
        _dateTimeService = dateTimeService;
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Suppliers
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SupplierDto(
                s.Id, s.Name, s.CompanyName, s.ContactPerson, s.Mobile, s.Email, s.GstNumber, s.SuppliedCategories, s.OutstandingBalance, s.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<SupplierDto> CreateSupplierAsync(SaveSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var supplier = new Supplier
        {
            Name = request.Name.Trim(),
            CompanyName = request.CompanyName?.Trim(),
            ContactPerson = request.ContactPerson?.Trim(),
            Mobile = request.Mobile.Trim(),
            Email = request.Email?.Trim(),
            Address = request.Address?.Trim(),
            GstNumber = request.GstNumber?.Trim(),
            SuppliedCategories = request.SuppliedCategories?.Trim(),
            PaymentTerms = request.PaymentTerms?.Trim(),
            IsActive = request.IsActive
        };

        await _dbContext.Suppliers.AddAsync(supplier, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new SupplierDto(
            supplier.Id, supplier.Name, supplier.CompanyName, supplier.ContactPerson, supplier.Mobile,
            supplier.Email, supplier.GstNumber, supplier.SuppliedCategories, supplier.OutstandingBalance, supplier.IsActive);
    }

    public async Task<IReadOnlyList<InventoryTransactionDto>> GetInventoryTransactionsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.InventoryTransactions
            .Include(t => t.Ingredient)
            .Include(t => t.Order)
            .Include(t => t.Supplier)
            .AsNoTracking()
            .OrderByDescending(t => t.TransactionAtUtc)
            .Take(100)
            .Select(t => new InventoryTransactionDto(
                t.Id,
                t.Ingredient.Name,
                t.Order != null ? t.Order.OrderNumber : null,
                t.Supplier != null ? t.Supplier.Name : null,
                t.TransactionType,
                t.Quantity,
                t.Unit,
                t.UnitCost,
                t.TransactionAtUtc,
                t.Remarks))
            .ToListAsync(cancellationToken);
    }

    public async Task<InventoryTransactionDto> RecordInventoryTransactionAsync(
        RecordInventoryTransactionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Quantity <= 0)
        {
            throw new BusinessRuleException("Transaction quantity must be greater than zero.");
        }

        var ingredient = await _dbContext.Ingredients.FirstOrDefaultAsync(i => i.Id == request.IngredientId, cancellationToken)
            ?? throw new NotFoundException(nameof(Ingredient), request.IngredientId);

        var delta = request.TransactionType switch
        {
            InventoryTransactionType.StockReceived or InventoryTransactionType.StockReturned => request.Quantity,
            InventoryTransactionType.StockConsumed or InventoryTransactionType.Wastage => -request.Quantity,
            InventoryTransactionType.StockAdjustment => request.Quantity,
            _ => 0m
        };

        if (ingredient.AvailableStockQuantity + delta < 0)
        {
            throw new BusinessRuleException($"Insufficient stock for {ingredient.Name}. Available: {ingredient.AvailableStockQuantity}");
        }

        ingredient.AvailableStockQuantity += delta;

        var tx = new InventoryTransaction
        {
            IngredientId = ingredient.Id,
            OrderId = request.OrderId,
            SupplierId = request.SupplierId,
            TransactionType = request.TransactionType,
            Quantity = request.Quantity,
            Unit = request.Unit,
            UnitCost = request.UnitCost,
            PurchaseDate = request.PurchaseDate,
            ExpiryDate = request.ExpiryDate,
            Remarks = request.Remarks?.Trim(),
            TransactionAtUtc = _dateTimeService.UtcNow
        };

        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);
        await _dbContext.InventoryTransactions.AddAsync(tx, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new InventoryTransactionDto(
            tx.Id, ingredient.Name, null, null, tx.TransactionType, tx.Quantity, tx.Unit, tx.UnitCost, tx.TransactionAtUtc, tx.Remarks);
    }

    public async Task<OrderProfitSummaryDto> GetOrderProfitSummaryAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        var expenses = await _dbContext.OrderExpenses
            .AsNoTracking()
            .Where(e => e.OrderId == orderId)
            .OrderByDescending(e => e.ExpenseDate)
            .Select(e => new OrderExpenseDto(
                e.Id, e.Category, e.Description, e.ExpenseDate, e.EstimatedAmount, e.ActualAmount, e.PaymentMethod, e.PaidBy, e.Remarks))
            .ToListAsync(cancellationToken);

        var totalEst = expenses.Sum(e => e.EstimatedAmount);
        var totalAct = expenses.Sum(e => e.ActualAmount);
        var estProfit = order.TotalAmount - totalEst;
        var actProfit = order.TotalAmount - totalAct;
        var pct = order.TotalAmount <= 0 ? 0m : Math.Round((actProfit / order.TotalAmount) * 100m, 2);

        return new OrderProfitSummaryDto(
            order.Id, order.OrderNumber, order.TotalAmount, totalEst, totalAct, estProfit, actProfit, pct, expenses);
    }

    public async Task<OrderExpenseDto> AddOrderExpenseAsync(CreateOrderExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var orderExists = await _dbContext.Orders.AnyAsync(o => o.Id == request.OrderId, cancellationToken);
        if (!orderExists)
        {
            throw new NotFoundException(nameof(Order), request.OrderId);
        }

        var expense = new OrderExpense
        {
            OrderId = request.OrderId,
            Category = request.Category,
            Description = request.Description.Trim(),
            ExpenseDate = request.ExpenseDate,
            EstimatedAmount = request.EstimatedAmount,
            ActualAmount = request.ActualAmount,
            PaymentMethod = request.PaymentMethod,
            PaidBy = request.PaidBy?.Trim(),
            Remarks = request.Remarks?.Trim()
        };

        await _dbContext.OrderExpenses.AddAsync(expense, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new OrderExpenseDto(
            expense.Id, expense.Category, expense.Description, expense.ExpenseDate,
            expense.EstimatedAmount, expense.ActualAmount, expense.PaymentMethod, expense.PaidBy, expense.Remarks);
    }

    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(30)
            .Select(n => new NotificationDto(n.Id, n.Type, n.Title, n.Message, n.ReferenceId, n.IsRead, n.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task MarkNotificationReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        var notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, cancellationToken);
        if (notification is not null)
        {
            notification.IsRead = true;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task SubmitFeedbackAsync(Guid customerUserId, SubmitFeedbackRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        if (order.Customer.UserId != customerUserId)
        {
            throw new UnauthorizedAccessException("You can only submit feedback for your own orders.");
        }

        if (order.OrderStatus != OrderStatus.Completed)
        {
            throw new BusinessRuleException("Feedback can only be submitted after order completion.");
        }

        if (await _dbContext.CustomerFeedbacks.AnyAsync(f => f.OrderId == order.Id, cancellationToken))
        {
            throw new BusinessRuleException("Feedback has already been submitted for this order.");
        }

        await _dbContext.CustomerFeedbacks.AddAsync(new CustomerFeedback
        {
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            Rating = Math.Clamp(request.Rating, 1, 5),
            FoodQualityRating = Math.Clamp(request.FoodQualityRating, 1, 5),
            ServiceRating = Math.Clamp(request.ServiceRating, 1, 5),
            Comments = request.Comments?.Trim()
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BusinessSettingDto>> GetBusinessSettingsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.BusinessSettings
            .AsNoTracking()
            .OrderBy(s => s.Key)
            .Select(s => new BusinessSettingDto(s.Key, s.Value, s.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BusinessSettingDto>> SaveBusinessSettingsAsync(SaveBusinessSettingsRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.BusinessSettings.ToListAsync(cancellationToken);
        foreach (var item in request.Settings)
        {
            var key = item.Key.Trim();
            var match = existing.FirstOrDefault(x => x.Key == key);
            if (match is null)
            {
                await _dbContext.BusinessSettings.AddAsync(new BusinessSetting
                {
                    Key = key,
                    Value = item.Value.Trim(),
                    Description = item.Description?.Trim()
                }, cancellationToken);
            }
            else
            {
                match.Value = item.Value.Trim();
                if (item.Description is not null) match.Description = item.Description.Trim();
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetBusinessSettingsAsync(cancellationToken);
    }
}
