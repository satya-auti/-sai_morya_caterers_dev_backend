using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Application.Common.Interfaces;
using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Application.DTOs.Inquiries;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;
using SaiMoryaCaterers.Domain.Exceptions;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class InquiryService : IInquiryService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeService _dateTimeService;

    public InquiryService(IApplicationDbContext dbContext, IDateTimeService dateTimeService)
    {
        _dbContext = dbContext;
        _dateTimeService = dateTimeService;
    }

    public async Task<InquiryDetailDto> CreateInquiryAsync(
        Guid currentUserId,
        CreateInquiryRequest request,
        CancellationToken cancellationToken = default)
    {
        var customerProfile = await _dbContext.CustomerProfiles
            .Include(cp => cp.User)
            .FirstOrDefaultAsync(cp => cp.UserId == currentUserId, cancellationToken)
            ?? throw new BusinessRuleException("Only registered customers can submit catering inquiries.");

        var functionTypeExists = await _dbContext.FunctionTypes
            .AnyAsync(ft => ft.Id == request.FunctionTypeId && ft.IsActive, cancellationToken);
        if (!functionTypeExists)
        {
            throw new NotFoundException(nameof(FunctionType), request.FunctionTypeId);
        }

        var year = _dateTimeService.IstNow.Year;
        var count = await _dbContext.Inquiries.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var inquiryNumber = $"SMC-INQ-{year}-{count:D4}";

        var inquiry = new Inquiry
        {
            InquiryNumber = inquiryNumber,
            CustomerId = customerProfile.Id,
            FunctionName = request.FunctionName.Trim(),
            FunctionTypeId = request.FunctionTypeId,
            FunctionStartDate = request.FunctionStartDate,
            FunctionEndDate = request.FunctionEndDate,
            FunctionStartTime = request.FunctionStartTime,
            FunctionEndTime = request.FunctionEndTime,
            VenueName = request.VenueName.Trim(),
            VenueAddress = request.VenueAddress.Trim(),
            VillageOrCity = request.VillageOrCity.Trim(),
            Taluka = request.Taluka.Trim(),
            District = request.District.Trim(),
            State = request.State.Trim(),
            PinCode = request.PinCode.Trim(),
            GoogleMapsLink = request.GoogleMapsLink?.Trim(),
            ContactPersonName = request.ContactPersonName.Trim(),
            ContactMobile = request.ContactMobile.Trim(),
            AlternateContactNumber = request.AlternateContactNumber?.Trim(),
            ExpectedTotalGuests = request.ExpectedTotalGuests,
            SpecialRequirements = request.SpecialRequirements?.Trim(),
            AdditionalNotes = request.AdditionalNotes?.Trim(),
            Status = InquiryStatus.NewInquiry
        };

        foreach (var mealReq in request.MealSchedules)
        {
            var meal = new InquiryMealSchedule
            {
                InquiryId = inquiry.Id,
                MealDate = mealReq.MealDate,
                MealType = mealReq.MealType,
                MealStartTime = mealReq.MealStartTime,
                MealEndTime = mealReq.MealEndTime,
                ExpectedGuests = mealReq.ExpectedGuests,
                MenuPackageId = mealReq.MenuPackageId,
                FoodTypePreference = mealReq.FoodTypePreference,
                RequiresJainFood = mealReq.RequiresJainFood,
                RequiresFastingFood = mealReq.RequiresFastingFood,
                SpecialFoodInstructions = mealReq.SpecialFoodInstructions?.Trim(),
                AdditionalFoodItemsText = mealReq.AdditionalFoodItemsText?.Trim(),
                ServiceRequirements = mealReq.ServiceRequirements?.Trim()
            };

            foreach (var foodItemId in mealReq.SelectedFoodItemIds.Distinct())
            {
                meal.SelectedFoodItems.Add(new InquiryMealMenuItem
                {
                    InquiryMealScheduleId = meal.Id,
                    FoodItemId = foodItemId
                });
            }

            inquiry.MealSchedules.Add(meal);
        }

        foreach (var svc in request.AdditionalServices)
        {
            if (string.IsNullOrWhiteSpace(svc.ServiceName)) continue;
            inquiry.AdditionalServices.Add(new InquiryAdditionalService
            {
                InquiryId = inquiry.Id,
                ServiceName = svc.ServiceName.Trim(),
                Details = svc.Details?.Trim()
            });
        }

        await _dbContext.Inquiries.AddAsync(inquiry, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetInquiryByIdAsync(inquiry.Id, currentUserId, false, cancellationToken);
    }

    public async Task<PagedResult<InquiryListItemDto>> GetInquiriesAsync(
        Guid currentUserId,
        bool isStaff,
        InquiryQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var inquiriesQuery = _dbContext.Inquiries
            .Include(i => i.Customer).ThenInclude(c => c.User)
            .Include(i => i.FunctionType)
            .Include(i => i.MealSchedules)
            .AsNoTracking()
            .AsQueryable();

        if (!isStaff)
        {
            inquiriesQuery = inquiriesQuery.Where(i => i.Customer.UserId == currentUserId);
        }

        if (query.Status.HasValue)
        {
            inquiriesQuery = inquiriesQuery.Where(i => i.Status == query.Status.Value);
        }

        if (query.FromDate.HasValue)
        {
            inquiriesQuery = inquiriesQuery.Where(i => i.FunctionStartDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            inquiriesQuery = inquiriesQuery.Where(i => i.FunctionStartDate <= query.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLower();
            inquiriesQuery = inquiriesQuery.Where(i =>
                i.InquiryNumber.ToLower().Contains(term) ||
                i.FunctionName.ToLower().Contains(term) ||
                i.Customer.User.FullName.ToLower().Contains(term) ||
                i.VillageOrCity.ToLower().Contains(term));
        }

        inquiriesQuery = query.SortBy?.ToLower() switch
        {
            "functiondate" => query.SortDescending ? inquiriesQuery.OrderByDescending(i => i.FunctionStartDate) : inquiriesQuery.OrderBy(i => i.FunctionStartDate),
            "guests" => query.SortDescending ? inquiriesQuery.OrderByDescending(i => i.ExpectedTotalGuests) : inquiriesQuery.OrderBy(i => i.ExpectedTotalGuests),
            _ => query.SortDescending ? inquiriesQuery.OrderBy(i => i.CreatedAtUtc) : inquiriesQuery.OrderByDescending(i => i.CreatedAtUtc)
        };

        var totalCount = await inquiriesQuery.CountAsync(cancellationToken);
        var items = await inquiriesQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(i => new InquiryListItemDto(
                i.Id,
                i.InquiryNumber,
                i.Customer.User.FullName,
                i.Customer.User.PrimaryMobile,
                i.FunctionName,
                i.FunctionType.Name,
                i.FunctionStartDate,
                i.FunctionEndDate,
                i.VillageOrCity,
                i.ExpectedTotalGuests,
                i.MealSchedules.Count,
                i.Status,
                i.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<InquiryListItemDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    public async Task<InquiryDetailDto> GetInquiryByIdAsync(
        Guid inquiryId,
        Guid currentUserId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var inquiry = await _dbContext.Inquiries
            .Include(i => i.Customer).ThenInclude(c => c.User)
            .Include(i => i.FunctionType)
            .Include(i => i.MealSchedules).ThenInclude(m => m.MenuPackage)
            .Include(i => i.MealSchedules).ThenInclude(m => m.SelectedFoodItems).ThenInclude(sf => sf.FoodItem)
            .Include(i => i.AdditionalServices)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == inquiryId, cancellationToken)
            ?? throw new NotFoundException(nameof(Inquiry), inquiryId);

        if (!isStaff && inquiry.Customer.UserId != currentUserId)
        {
            throw new UnauthorizedAccessException("You do not have permission to view this inquiry.");
        }

        return new InquiryDetailDto(
            inquiry.Id,
            inquiry.InquiryNumber,
            inquiry.CustomerId,
            inquiry.Customer.CustomerCode,
            inquiry.Customer.User.FullName,
            inquiry.Customer.User.Email,
            inquiry.Customer.User.PrimaryMobile,
            inquiry.FunctionName,
            inquiry.FunctionTypeId,
            inquiry.FunctionType.Name,
            inquiry.FunctionStartDate,
            inquiry.FunctionEndDate,
            inquiry.FunctionStartTime,
            inquiry.FunctionEndTime,
            inquiry.VenueName,
            inquiry.VenueAddress,
            inquiry.VillageOrCity,
            inquiry.Taluka,
            inquiry.District,
            inquiry.State,
            inquiry.PinCode,
            inquiry.GoogleMapsLink,
            inquiry.ContactPersonName,
            inquiry.ContactMobile,
            inquiry.AlternateContactNumber,
            inquiry.ExpectedTotalGuests,
            inquiry.SpecialRequirements,
            inquiry.AdditionalNotes,
            isStaff ? inquiry.InternalNotes : null,
            inquiry.Status,
            inquiry.CreatedAtUtc,
            inquiry.MealSchedules
                .OrderBy(m => m.MealDate)
                .ThenBy(m => m.MealType)
                .Select(m => new InquiryMealScheduleDto(
                    m.Id,
                    m.MealDate,
                    m.MealType,
                    m.MealStartTime,
                    m.MealEndTime,
                    m.ExpectedGuests,
                    m.MenuPackageId,
                    m.MenuPackage?.Name,
                    m.FoodTypePreference,
                    m.RequiresJainFood,
                    m.RequiresFastingFood,
                    m.SpecialFoodInstructions,
                    m.AdditionalFoodItemsText,
                    m.ServiceRequirements,
                    m.SelectedFoodItems.Select(sf => new InquiryMealFoodItemDto(
                        sf.FoodItemId,
                        sf.FoodItem.Name,
                        sf.FoodItem.MarathiName,
                        sf.FoodItem.FoodType)).ToList()))
                .ToList(),
            inquiry.AdditionalServices
                .Select(s => new InquiryAdditionalServiceRequest(s.ServiceName, s.Details))
                .ToList());
    }

    public async Task<InquiryDetailDto> UpdateInquiryStatusAsync(
        Guid inquiryId,
        UpdateInquiryStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var inquiry = await _dbContext.Inquiries
            .Include(i => i.Customer)
            .FirstOrDefaultAsync(i => i.Id == inquiryId, cancellationToken)
            ?? throw new NotFoundException(nameof(Inquiry), inquiryId);

        inquiry.Status = request.Status;
        if (request.InternalNotes is not null)
        {
            inquiry.InternalNotes = request.InternalNotes.Trim();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetInquiryByIdAsync(inquiryId, inquiry.Customer.UserId, true, cancellationToken);
    }
}
