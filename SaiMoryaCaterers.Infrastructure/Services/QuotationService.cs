using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Orders;
using SaiMoryaCaterers.Application.DTOs.Quotations;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class QuotationService : IQuotationService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeService _dateTimeService;
    private readonly IOrderService _orderService;

    public QuotationService(
        IApplicationDbContext dbContext,
        IDateTimeService dateTimeService,
        IOrderService orderService)
    {
        _dbContext = dbContext;
        _dateTimeService = dateTimeService;
        _orderService = orderService;
    }

    public async Task<QuotationDetailDto> CreateQuotationAsync(
        Guid staffUserId,
        CreateQuotationRequest request,
        CancellationToken cancellationToken = default)
    {
        var customerExists = await _dbContext.CustomerProfiles.AnyAsync(c => c.Id == request.CustomerId, cancellationToken);
        if (!customerExists)
        {
            throw new NotFoundException(nameof(CustomerProfile), request.CustomerId);
        }

        if (request.Items.Count == 0)
        {
            throw new BusinessRuleException("Quotation must include at least one line item.");
        }

        var todayIst = DateOnly.FromDateTime(_dateTimeService.IstNow);
        var count = await _dbContext.Quotations.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var quotationNumber = $"SMC-QT-{todayIst.Year}-{count:D4}";

        var subtotal = 0m;
        var quotation = new Quotation
        {
            QuotationNumber = quotationNumber,
            Version = 1,
            CustomerId = request.CustomerId,
            InquiryId = request.InquiryId,
            QuotationDate = todayIst,
            ValidUntilDate = request.ValidUntilDate,
            AdditionalFoodCharges = request.AdditionalFoodCharges,
            StaffCharges = request.StaffCharges,
            TransportationCharges = request.TransportationCharges,
            EquipmentCharges = request.EquipmentCharges,
            OtherCharges = request.OtherCharges,
            DiscountAmount = request.DiscountAmount,
            TaxAmount = request.TaxAmount,
            RequiredAdvanceAmount = request.RequiredAdvanceAmount,
            TermsAndConditions = request.TermsAndConditions?.Trim(),
            Notes = request.Notes?.Trim(),
            Status = QuotationStatus.Draft
        };

        foreach (var itemReq in request.Items)
        {
            var lineTotal = itemReq.GuestCount * itemReq.RatePerPerson;
            subtotal += lineTotal;

            quotation.Items.Add(new QuotationItem
            {
                QuotationId = quotation.Id,
                MealDate = itemReq.MealDate,
                MealType = itemReq.MealType,
                Description = itemReq.Description.Trim(),
                MenuPackageId = itemReq.MenuPackageId,
                GuestCount = itemReq.GuestCount,
                RatePerPerson = itemReq.RatePerPerson,
                LineTotal = lineTotal
            });
        }

        quotation.Subtotal = subtotal;
        quotation.FinalAmount = Math.Max(0m,
            subtotal
            + request.AdditionalFoodCharges
            + request.StaffCharges
            + request.TransportationCharges
            + request.EquipmentCharges
            + request.OtherCharges
            - request.DiscountAmount
            + request.TaxAmount);

        await _dbContext.Quotations.AddAsync(quotation, cancellationToken);

        if (request.InquiryId.HasValue)
        {
            var inquiry = await _dbContext.Inquiries.FirstOrDefaultAsync(i => i.Id == request.InquiryId.Value, cancellationToken);
            if (inquiry is not null && inquiry.Status is InquiryStatus.NewInquiry or InquiryStatus.UnderReview)
            {
                inquiry.Status = InquiryStatus.QuotationPrepared;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(quotation.Id, staffUserId, true, cancellationToken);
    }

    public async Task<PagedResult<QuotationListItemDto>> GetQuotationsAsync(
        Guid currentUserId,
        bool isStaff,
        QuotationQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var qQuery = _dbContext.Quotations
            .Include(q => q.Customer).ThenInclude(c => c.User)
            .Include(q => q.Inquiry)
            .AsNoTracking()
            .AsQueryable();

        if (!isStaff)
        {
            qQuery = qQuery.Where(q => q.Customer.UserId == currentUserId && q.Status != QuotationStatus.Draft);
        }

        if (query.Status.HasValue)
        {
            qQuery = qQuery.Where(q => q.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            qQuery = qQuery.Where(q =>
                q.QuotationNumber.ToLower().Contains(term) ||
                q.Customer.User.FullName.ToLower().Contains(term) ||
                (q.Inquiry != null && q.Inquiry.InquiryNumber.ToLower().Contains(term)));
        }

        qQuery = qQuery.OrderByDescending(q => q.CreatedAtUtc);

        var totalCount = await qQuery.CountAsync(cancellationToken);
        var items = await qQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(q => new QuotationListItemDto(
                q.Id,
                q.QuotationNumber,
                q.Version,
                q.Customer.User.FullName,
                q.Customer.User.PrimaryMobile,
                q.Inquiry != null ? q.Inquiry.InquiryNumber : null,
                q.QuotationDate,
                q.ValidUntilDate,
                q.FinalAmount,
                q.RequiredAdvanceAmount,
                q.Status))
            .ToListAsync(cancellationToken);

        return new PagedResult<QuotationListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    public async Task<QuotationDetailDto> GetByIdAsync(
        Guid quotationId,
        Guid currentUserId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var quotation = await _dbContext.Quotations
            .Include(q => q.Customer).ThenInclude(c => c.User)
            .Include(q => q.Inquiry)
            .Include(q => q.Items).ThenInclude(i => i.MenuPackage)
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == quotationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Quotation), quotationId);

        if (!isStaff && quotation.Customer.UserId != currentUserId)
        {
            throw new UnauthorizedAccessException("You do not have permission to view this quotation.");
        }

        return new QuotationDetailDto(
            quotation.Id,
            quotation.QuotationNumber,
            quotation.Version,
            quotation.CustomerId,
            quotation.Customer.CustomerCode,
            quotation.Customer.User.FullName,
            quotation.Customer.User.Email,
            quotation.Customer.User.PrimaryMobile,
            quotation.InquiryId,
            quotation.Inquiry?.InquiryNumber,
            quotation.Inquiry?.FunctionName,
            quotation.QuotationDate,
            quotation.ValidUntilDate,
            quotation.Subtotal,
            quotation.AdditionalFoodCharges,
            quotation.StaffCharges,
            quotation.TransportationCharges,
            quotation.EquipmentCharges,
            quotation.OtherCharges,
            quotation.DiscountAmount,
            quotation.TaxAmount,
            quotation.FinalAmount,
            quotation.RequiredAdvanceAmount,
            quotation.TermsAndConditions,
            quotation.Notes,
            quotation.CustomerFeedbackNotes,
            quotation.Status,
            quotation.Items.Select(i => new QuotationItemDto(
                i.Id,
                i.MealDate,
                i.MealType,
                i.Description,
                i.MenuPackageId,
                i.MenuPackage?.Name,
                i.GuestCount,
                i.RatePerPerson,
                i.LineTotal)).ToList());
    }

    public async Task<QuotationDetailDto> SendQuotationAsync(Guid quotationId, CancellationToken cancellationToken = default)
    {
        var quotation = await _dbContext.Quotations
            .Include(q => q.Inquiry)
            .Include(q => q.Customer)
            .FirstOrDefaultAsync(q => q.Id == quotationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Quotation), quotationId);

        quotation.Status = QuotationStatus.Sent;
        if (quotation.Inquiry is not null)
        {
            quotation.Inquiry.Status = InquiryStatus.QuotationSent;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(quotationId, quotation.Customer.UserId, true, cancellationToken);
    }

    public async Task<QuotationDetailDto> RespondToQuotationAsync(
        Guid quotationId,
        Guid customerUserId,
        CustomerQuotationActionRequest request,
        CancellationToken cancellationToken = default)
    {
        var quotation = await _dbContext.Quotations
            .Include(q => q.Customer)
            .FirstOrDefaultAsync(q => q.Id == quotationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Quotation), quotationId);

        if (quotation.Customer.UserId != customerUserId)
        {
            throw new UnauthorizedAccessException("You cannot respond to another customer's quotation.");
        }

        if (quotation.Status is QuotationStatus.Accepted or QuotationStatus.Rejected)
        {
            throw new BusinessRuleException($"Quotation is already {quotation.Status}.");
        }

        quotation.CustomerFeedbackNotes = request.FeedbackNotes?.Trim();
        quotation.Status = request.Accept
            ? QuotationStatus.Accepted
            : request.RequestChanges
                ? QuotationStatus.UnderDiscussion
                : QuotationStatus.Rejected;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(quotationId, customerUserId, false, cancellationToken);
    }

    public async Task<OrderDetailDto> ConvertToOrderAsync(
        Guid quotationId,
        Guid staffUserId,
        CancellationToken cancellationToken = default)
    {
        var quotation = await _dbContext.Quotations
            .Include(q => q.Inquiry).ThenInclude(i => i!.MealSchedules).ThenInclude(m => m.SelectedFoodItems)
            .Include(q => q.Inquiry).ThenInclude(i => i!.AdditionalServices)
            .Include(q => q.Items)
            .FirstOrDefaultAsync(q => q.Id == quotationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Quotation), quotationId);

        if (await _dbContext.Orders.AnyAsync(o => o.QuotationId == quotationId, cancellationToken))
        {
            throw new BusinessRuleException("An order has already been created from this quotation.");
        }

        var todayIst = DateOnly.FromDateTime(_dateTimeService.IstNow);
        var orderCount = await _dbContext.Orders.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var orderNumber = $"SMC-ORD-{todayIst.Year}-{orderCount:D4}";

        var defaultFunctionTypeId = quotation.Inquiry?.FunctionTypeId
            ?? await _dbContext.FunctionTypes.Select(ft => ft.Id).FirstAsync(cancellationToken);

        var order = new Order
        {
            OrderNumber = orderNumber,
            CustomerId = quotation.CustomerId,
            InquiryId = quotation.InquiryId,
            QuotationId = quotation.Id,
            FunctionName = quotation.Inquiry?.FunctionName ?? $"Catering Event ({quotation.QuotationNumber})",
            FunctionTypeId = defaultFunctionTypeId,
            FunctionStartDate = quotation.Inquiry?.FunctionStartDate ?? todayIst,
            FunctionEndDate = quotation.Inquiry?.FunctionEndDate ?? todayIst,
            FunctionStartTime = quotation.Inquiry?.FunctionStartTime,
            FunctionEndTime = quotation.Inquiry?.FunctionEndTime,
            VenueName = quotation.Inquiry?.VenueName ?? "TBD",
            VenueAddress = quotation.Inquiry?.VenueAddress ?? "TBD",
            VillageOrCity = quotation.Inquiry?.VillageOrCity ?? "TBD",
            Taluka = quotation.Inquiry?.Taluka ?? "TBD",
            District = quotation.Inquiry?.District ?? "TBD",
            State = quotation.Inquiry?.State ?? "Maharashtra",
            PinCode = quotation.Inquiry?.PinCode ?? "000000",
            GoogleMapsLink = quotation.Inquiry?.GoogleMapsLink,
            ContactPersonName = quotation.Inquiry?.ContactPersonName ?? "Customer",
            ContactMobile = quotation.Inquiry?.ContactMobile ?? "0000000000",
            AlternateContactNumber = quotation.Inquiry?.AlternateContactNumber,
            ExpectedTotalGuests = quotation.Inquiry?.ExpectedTotalGuests ?? quotation.Items.Sum(i => i.GuestCount),
            Subtotal = quotation.Subtotal,
            DiscountAmount = quotation.DiscountAmount,
            TaxAmount = quotation.TaxAmount,
            TotalAmount = quotation.FinalAmount,
            RequiredAdvanceAmount = quotation.RequiredAdvanceAmount,
            OrderStatus = OrderStatus.Tentative,
            PaymentStatus = OrderPaymentStatus.Unpaid,
            SpecialRequirements = quotation.Inquiry?.SpecialRequirements
        };

        if (quotation.Inquiry is not null)
        {
            foreach (var m in quotation.Inquiry.MealSchedules)
            {
                var orderMeal = new OrderMealSchedule
                {
                    OrderId = order.Id,
                    MealDate = m.MealDate,
                    MealType = m.MealType,
                    MealStartTime = m.MealStartTime,
                    MealEndTime = m.MealEndTime,
                    ExpectedGuests = m.ExpectedGuests,
                    MenuPackageId = m.MenuPackageId,
                    FoodTypePreference = m.FoodTypePreference,
                    RequiresJainFood = m.RequiresJainFood,
                    RequiresFastingFood = m.RequiresFastingFood,
                    SpecialFoodInstructions = m.SpecialFoodInstructions,
                    AdditionalFoodItemsText = m.AdditionalFoodItemsText,
                    ServiceRequirements = m.ServiceRequirements
                };

                foreach (var fi in m.SelectedFoodItems)
                {
                    orderMeal.SelectedFoodItems.Add(new OrderMenuItem
                    {
                        OrderMealScheduleId = orderMeal.Id,
                        FoodItemId = fi.FoodItemId,
                        Notes = fi.Notes
                    });
                }

                order.MealSchedules.Add(orderMeal);
            }

            foreach (var svc in quotation.Inquiry.AdditionalServices)
            {
                order.AdditionalServices.Add(new OrderAdditionalService
                {
                    OrderId = order.Id,
                    ServiceName = svc.ServiceName,
                    Details = svc.Details
                });
            }

            quotation.Inquiry.Status = InquiryStatus.ConvertedToOrder;
        }

        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            PreviousStatus = null,
            NewStatus = OrderStatus.Tentative,
            Remarks = $"Converted from Quotation {quotation.QuotationNumber}",
            ChangedByUserId = staffUserId,
            ChangedAtUtc = _dateTimeService.UtcNow
        });

        if (quotation.Status != QuotationStatus.Accepted)
        {
            quotation.Status = QuotationStatus.Accepted;
        }

        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);
        await _dbContext.Orders.AddAsync(order, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await _orderService.GetByIdAsync(order.Id, staffUserId, true, cancellationToken);
    }
}
