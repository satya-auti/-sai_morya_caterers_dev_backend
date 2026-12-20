using SaiMoryaCaterers.Application.Common.Models;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Application.DTOs.Quotations;

public sealed class QuotationQueryRequest : PagedRequest
{
    public QuotationStatus? Status { get; set; }
}

public sealed record QuotationItemRequest(
    DateOnly? MealDate,
    MealType? MealType,
    string Description,
    Guid? MenuPackageId,
    int GuestCount,
    decimal RatePerPerson);

public sealed record CreateQuotationRequest(
    Guid CustomerId,
    Guid? InquiryId,
    DateOnly ValidUntilDate,
    decimal AdditionalFoodCharges,
    decimal StaffCharges,
    decimal TransportationCharges,
    decimal EquipmentCharges,
    decimal OtherCharges,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal RequiredAdvanceAmount,
    string? TermsAndConditions,
    string? Notes,
    IReadOnlyList<QuotationItemRequest> Items);

public sealed record CustomerQuotationActionRequest(
    bool Accept,
    bool RequestChanges,
    string? FeedbackNotes);

public sealed record QuotationListItemDto(
    Guid Id,
    string QuotationNumber,
    int Version,
    string CustomerName,
    string CustomerMobile,
    string? InquiryNumber,
    DateOnly QuotationDate,
    DateOnly ValidUntilDate,
    decimal FinalAmount,
    decimal RequiredAdvanceAmount,
    QuotationStatus Status);

public sealed record QuotationItemDto(
    Guid Id,
    DateOnly? MealDate,
    MealType? MealType,
    string Description,
    Guid? MenuPackageId,
    string? MenuPackageName,
    int GuestCount,
    decimal RatePerPerson,
    decimal LineTotal);

public sealed record QuotationDetailDto(
    Guid Id,
    string QuotationNumber,
    int Version,
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    string CustomerEmail,
    string CustomerMobile,
    Guid? InquiryId,
    string? InquiryNumber,
    string? FunctionName,
    DateOnly QuotationDate,
    DateOnly ValidUntilDate,
    decimal Subtotal,
    decimal AdditionalFoodCharges,
    decimal StaffCharges,
    decimal TransportationCharges,
    decimal EquipmentCharges,
    decimal OtherCharges,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal FinalAmount,
    decimal RequiredAdvanceAmount,
    string? TermsAndConditions,
    string? Notes,
    string? CustomerFeedbackNotes,
    QuotationStatus Status,
    IReadOnlyList<QuotationItemDto> Items);
