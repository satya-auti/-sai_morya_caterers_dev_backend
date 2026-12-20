using SaiMoryaCaterers.Domain.Common;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Domain.Entities;

public class Quotation : SoftDeletableEntity
{
    public string QuotationNumber { get; set; } = string.Empty;
    public int Version { get; set; } = 1;

    public Guid CustomerId { get; set; }
    public CustomerProfile Customer { get; set; } = null!;

    public Guid? InquiryId { get; set; }
    public Inquiry? Inquiry { get; set; }

    public DateOnly QuotationDate { get; set; }
    public DateOnly ValidUntilDate { get; set; }

    public decimal Subtotal { get; set; }
    public decimal AdditionalFoodCharges { get; set; }
    public decimal StaffCharges { get; set; }
    public decimal TransportationCharges { get; set; }
    public decimal EquipmentCharges { get; set; }
    public decimal OtherCharges { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public decimal RequiredAdvanceAmount { get; set; }

    public string? TermsAndConditions { get; set; }
    public string? Notes { get; set; }
    public string? CustomerFeedbackNotes { get; set; }

    public QuotationStatus Status { get; set; } = QuotationStatus.Draft;
    public Guid? ApprovedByUserId { get; set; }
    public uint RowVersion { get; set; }

    public ICollection<QuotationItem> Items { get; set; } = new List<QuotationItem>();
}

public class QuotationItem : BaseEntity
{
    public Guid QuotationId { get; set; }
    public Quotation Quotation { get; set; } = null!;

    public DateOnly? MealDate { get; set; }
    public MealType? MealType { get; set; }
    public string Description { get; set; } = string.Empty;

    public Guid? MenuPackageId { get; set; }
    public MenuPackage? MenuPackage { get; set; }

    public int GuestCount { get; set; }
    public decimal RatePerPerson { get; set; }
    public decimal LineTotal { get; set; }
}
