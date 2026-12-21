using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Orders;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class OrderService : IOrderService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeService _dateTimeService;

    public OrderService(IApplicationDbContext dbContext, IDateTimeService dateTimeService)
    {
        _dbContext = dbContext;
        _dateTimeService = dateTimeService;
    }

    public async Task<IReadOnlyList<CustomerOptionDto>> GetCustomerOptionsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.CustomerProfiles
            .Include(c => c.User)
            .AsNoTracking()
            .OrderBy(c => c.User.FullName)
            .Select(c => new CustomerOptionDto(c.Id, c.CustomerCode, c.User.FullName, c.User.PrimaryMobile))
            .ToListAsync(cancellationToken);
    }

    public async Task<OrderDetailDto> CreateManualOrderAsync(
        CreateManualOrderRequest request,
        Guid staffUserId,
        CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.CustomerProfiles
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerProfile), request.CustomerId);

        var todayIst = DateOnly.FromDateTime(_dateTimeService.IstNow);
        var orderCount = await _dbContext.Orders.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var orderNumber = $"SMC-ORD-{todayIst.Year}-{orderCount:D4}";

        var subtotal = request.MealSchedules.Sum(m => m.ExpectedGuests * m.RatePerPerson);
        var total = Math.Max(0m, subtotal - request.DiscountAmount + request.TaxAmount);

        var order = new Order
        {
            OrderNumber = orderNumber,
            CustomerId = customer.Id,
            FunctionName = request.FunctionName.Trim(),
            FunctionTypeId = request.FunctionTypeId,
            FunctionStartDate = request.FunctionStartDate,
            FunctionEndDate = request.FunctionEndDate,
            VenueName = request.VenueName.Trim(),
            VenueAddress = request.VenueAddress.Trim(),
            VillageOrCity = request.VillageOrCity.Trim(),
            Taluka = request.Taluka.Trim(),
            District = request.District.Trim(),
            State = request.State.Trim(),
            PinCode = request.PinCode.Trim(),
            ContactPersonName = request.ContactPersonName.Trim(),
            ContactMobile = request.ContactMobile.Trim(),
            ExpectedTotalGuests = request.ExpectedTotalGuests,
            Subtotal = subtotal,
            DiscountAmount = request.DiscountAmount,
            TaxAmount = request.TaxAmount,
            TotalAmount = total,
            RequiredAdvanceAmount = request.RequiredAdvanceAmount,
            OrderStatus = request.InitialStatus,
            PaymentStatus = OrderPaymentStatus.Unpaid
        };

        foreach (var m in request.MealSchedules)
        {
            var meal = new OrderMealSchedule
            {
                OrderId = order.Id,
                MealDate = m.MealDate,
                MealType = m.MealType,
                ExpectedGuests = m.ExpectedGuests,
                MenuPackageId = m.MenuPackageId,
                RatePerPerson = m.RatePerPerson,
                FoodTypePreference = m.FoodTypePreference
            };
            foreach (var fid in m.SelectedFoodItemIds.Distinct())
            {
                meal.SelectedFoodItems.Add(new OrderMenuItem
                {
                    OrderMealScheduleId = meal.Id,
                    FoodItemId = fid
                });
            }
            order.MealSchedules.Add(meal);
        }

        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            PreviousStatus = null,
            NewStatus = request.InitialStatus,
            Remarks = "Manual order created",
            ChangedByUserId = staffUserId,
            ChangedAtUtc = _dateTimeService.UtcNow
        });

        await _dbContext.Orders.AddAsync(order, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(order.Id, staffUserId, true, cancellationToken);
    }

    public async Task<PagedResult<OrderListItemDto>> GetOrdersAsync(
        Guid currentUserId,
        bool isStaff,
        OrderQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var ordersQuery = _dbContext.Orders
            .Include(o => o.Customer).ThenInclude(c => c.User)
            .Include(o => o.FunctionType)
            .AsNoTracking()
            .AsQueryable();

        if (!isStaff)
        {
            ordersQuery = ordersQuery.Where(o => o.Customer.UserId == currentUserId);
        }

        if (query.Status.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.OrderStatus == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Classification))
        {
            var todayIst = DateOnly.FromDateTime(_dateTimeService.IstNow);
            ordersQuery = query.Classification.ToLowerInvariant() switch
            {
                "tentative" => ordersQuery.Where(o => o.OrderStatus == OrderStatus.Tentative),
                "confirmed" => ordersQuery.Where(o => o.OrderStatus == OrderStatus.Confirmed),
                "upcoming" => ordersQuery.Where(o => o.FunctionStartDate >= todayIst &&
                    o.OrderStatus != OrderStatus.Completed &&
                    o.OrderStatus != OrderStatus.Cancelled &&
                    o.OrderStatus != OrderStatus.Rejected),
                "active" => ordersQuery.Where(o =>
                    o.OrderStatus == OrderStatus.PreparationInProgress ||
                    o.OrderStatus == OrderStatus.ReadyForExecution ||
                    o.OrderStatus == OrderStatus.InProgress),
                "completed" => ordersQuery.Where(o => o.OrderStatus == OrderStatus.Completed),
                "cancelled" => ordersQuery.Where(o => o.OrderStatus == OrderStatus.Cancelled || o.OrderStatus == OrderStatus.Rejected),
                _ => ordersQuery
            };
        }

        if (query.FromDate.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.FunctionStartDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.FunctionStartDate <= query.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            ordersQuery = ordersQuery.Where(o =>
                o.OrderNumber.ToLower().Contains(term) ||
                o.FunctionName.ToLower().Contains(term) ||
                o.Customer.User.FullName.ToLower().Contains(term) ||
                o.VillageOrCity.ToLower().Contains(term));
        }

        ordersQuery = ordersQuery.OrderByDescending(o => o.FunctionStartDate);

        var totalCount = await ordersQuery.CountAsync(cancellationToken);
        var items = await ordersQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(o => new OrderListItemDto(
                o.Id,
                o.OrderNumber,
                o.Customer.User.FullName,
                o.Customer.User.PrimaryMobile,
                o.FunctionName,
                o.FunctionType.Name,
                o.FunctionStartDate,
                o.FunctionEndDate,
                o.VillageOrCity,
                o.ExpectedTotalGuests,
                o.TotalAmount,
                o.OrderStatus,
                o.PaymentStatus))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    public async Task<OrderDetailDto> GetByIdAsync(
        Guid orderId,
        Guid currentUserId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Customer).ThenInclude(c => c.User)
            .Include(o => o.FunctionType)
            .Include(o => o.MealSchedules).ThenInclude(m => m.MenuPackage)
            .Include(o => o.MealSchedules).ThenInclude(m => m.SelectedFoodItems).ThenInclude(sf => sf.FoodItem)
            .Include(o => o.AdditionalServices)
            .Include(o => o.StatusHistory)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (!isStaff && order.Customer.UserId != currentUserId)
        {
            throw new UnauthorizedAccessException("You do not have permission to view this order.");
        }

        return new OrderDetailDto(
            order.Id,
            order.OrderNumber,
            order.CustomerId,
            order.Customer.CustomerCode,
            order.Customer.User.FullName,
            order.Customer.User.PrimaryMobile,
            order.Customer.User.Email,
            order.FunctionName,
            order.FunctionType.Name,
            order.FunctionStartDate,
            order.FunctionEndDate,
            order.VenueName,
            order.VenueAddress,
            order.VillageOrCity,
            order.District,
            order.PinCode,
            order.GoogleMapsLink,
            order.ContactPersonName,
            order.ContactMobile,
            order.ExpectedTotalGuests,
            order.Subtotal,
            order.DiscountAmount,
            order.TaxAmount,
            order.TotalAmount,
            order.RequiredAdvanceAmount,
            order.OrderStatus,
            order.PaymentStatus,
            order.SpecialRequirements,
            isStaff ? order.OperationalNotes : null,
            order.CancellationReason,
            order.MealSchedules
                .OrderBy(m => m.MealDate)
                .ThenBy(m => m.MealType)
                .Select(m => new OrderMealDto(
                    m.Id,
                    m.MealDate,
                    m.MealType,
                    m.ExpectedGuests,
                    m.MenuPackage?.Name,
                    m.RatePerPerson,
                    m.FoodTypePreference,
                    m.RequiresJainFood,
                    m.RequiresFastingFood,
                    m.SpecialFoodInstructions,
                    m.SelectedFoodItems.Select(sf => sf.FoodItem.Name).ToList()))
                .ToList(),
            order.AdditionalServices.Select(s => s.ServiceName).ToList(),
            order.StatusHistory
                .OrderByDescending(h => h.ChangedAtUtc)
                .Select(h => new OrderStatusHistoryDto(h.PreviousStatus, h.NewStatus, h.Remarks, h.ChangedAtUtc))
                .ToList());
    }

    public async Task<OrderDetailDto> UpdateOrderStatusAsync(
        Guid orderId,
        Guid staffUserId,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (request.NewStatus == OrderStatus.Cancelled && string.IsNullOrWhiteSpace(request.CancellationReason))
        {
            throw new BusinessRuleException("A cancellation reason is required when cancelling an order.");
        }

        var previous = order.OrderStatus;
        order.OrderStatus = request.NewStatus;
        if (!string.IsNullOrWhiteSpace(request.CancellationReason))
        {
            order.CancellationReason = request.CancellationReason.Trim();
        }

        await _dbContext.OrderStatusHistories.AddAsync(new OrderStatusHistory
        {
            OrderId = order.Id,
            PreviousStatus = previous,
            NewStatus = request.NewStatus,
            Remarks = request.Remarks?.Trim(),
            ChangedByUserId = staffUserId,
            ChangedAtUtc = _dateTimeService.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(orderId, order.Customer.UserId, true, cancellationToken);
    }
}
