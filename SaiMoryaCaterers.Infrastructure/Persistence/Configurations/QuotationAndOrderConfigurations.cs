using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaiMoryaCaterers.Domain.Entities;

namespace SaiMoryaCaterers.Infrastructure.Persistence.Configurations;

public class QuotationConfiguration : IEntityTypeConfiguration<Quotation>
{
    public void Configure(EntityTypeBuilder<Quotation> builder)
    {
        builder.ToTable("Quotations");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.QuotationNumber).HasMaxLength(30).IsRequired();
        builder.Property(q => q.Subtotal).HasPrecision(18, 2);
        builder.Property(q => q.AdditionalFoodCharges).HasPrecision(18, 2);
        builder.Property(q => q.StaffCharges).HasPrecision(18, 2);
        builder.Property(q => q.TransportationCharges).HasPrecision(18, 2);
        builder.Property(q => q.EquipmentCharges).HasPrecision(18, 2);
        builder.Property(q => q.OtherCharges).HasPrecision(18, 2);
        builder.Property(q => q.DiscountAmount).HasPrecision(18, 2);
        builder.Property(q => q.TaxAmount).HasPrecision(18, 2);
        builder.Property(q => q.FinalAmount).HasPrecision(18, 2);
        builder.Property(q => q.RequiredAdvanceAmount).HasPrecision(18, 2);
        builder.Property(q => q.TermsAndConditions).HasMaxLength(2000);
        builder.Property(q => q.Notes).HasMaxLength(1000);
        builder.Property(q => q.CustomerFeedbackNotes).HasMaxLength(1000);
        builder.Property(q => q.RowVersion).IsRowVersion();

        builder.HasIndex(q => q.QuotationNumber).IsUnique();
        builder.HasIndex(q => q.CustomerId);
        builder.HasIndex(q => q.Status);

        builder.HasOne(q => q.Customer)
            .WithMany()
            .HasForeignKey(q => q.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(q => q.Inquiry)
            .WithMany()
            .HasForeignKey(q => q.InquiryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasQueryFilter(q => !q.IsDeleted);
    }
}

public class QuotationItemConfiguration : IEntityTypeConfiguration<QuotationItem>
{
    public void Configure(EntityTypeBuilder<QuotationItem> builder)
    {
        builder.ToTable("QuotationItems");
        builder.HasKey(qi => qi.Id);

        builder.Property(qi => qi.Description).HasMaxLength(300).IsRequired();
        builder.Property(qi => qi.RatePerPerson).HasPrecision(18, 2);
        builder.Property(qi => qi.LineTotal).HasPrecision(18, 2);

        builder.HasOne(qi => qi.Quotation)
            .WithMany(q => q.Items)
            .HasForeignKey(qi => qi.QuotationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(qi => qi.MenuPackage)
            .WithMany()
            .HasForeignKey(qi => qi.MenuPackageId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.OrderNumber).HasMaxLength(30).IsRequired();
        builder.Property(o => o.FunctionName).HasMaxLength(200).IsRequired();
        builder.Property(o => o.VenueName).HasMaxLength(200).IsRequired();
        builder.Property(o => o.VenueAddress).HasMaxLength(500).IsRequired();
        builder.Property(o => o.VillageOrCity).HasMaxLength(120).IsRequired();
        builder.Property(o => o.Taluka).HasMaxLength(120).IsRequired();
        builder.Property(o => o.District).HasMaxLength(120).IsRequired();
        builder.Property(o => o.State).HasMaxLength(100).IsRequired();
        builder.Property(o => o.PinCode).HasMaxLength(10).IsRequired();
        builder.Property(o => o.GoogleMapsLink).HasMaxLength(500);
        builder.Property(o => o.ContactPersonName).HasMaxLength(150).IsRequired();
        builder.Property(o => o.ContactMobile).HasMaxLength(20).IsRequired();
        builder.Property(o => o.AlternateContactNumber).HasMaxLength(20);

        builder.Property(o => o.Subtotal).HasPrecision(18, 2);
        builder.Property(o => o.DiscountAmount).HasPrecision(18, 2);
        builder.Property(o => o.TaxAmount).HasPrecision(18, 2);
        builder.Property(o => o.TotalAmount).HasPrecision(18, 2);
        builder.Property(o => o.RequiredAdvanceAmount).HasPrecision(18, 2);
        builder.Property(o => o.SpecialRequirements).HasMaxLength(1000);
        builder.Property(o => o.OperationalNotes).HasMaxLength(2000);
        builder.Property(o => o.CancellationReason).HasMaxLength(500);
        builder.Property(o => o.RowVersion).IsRowVersion();

        builder.HasIndex(o => o.OrderNumber).IsUnique();
        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => o.OrderStatus);
        builder.HasIndex(o => o.PaymentStatus);
        builder.HasIndex(o => o.FunctionStartDate);

        builder.HasOne(o => o.Customer)
            .WithMany()
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.FunctionType)
            .WithMany()
            .HasForeignKey(o => o.FunctionTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.AssignedManager)
            .WithMany()
            .HasForeignKey(o => o.AssignedManagerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasQueryFilter(o => !o.IsDeleted);
    }
}

public class OrderMealScheduleConfiguration : IEntityTypeConfiguration<OrderMealSchedule>
{
    public void Configure(EntityTypeBuilder<OrderMealSchedule> builder)
    {
        builder.ToTable("OrderMealSchedules");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.RatePerPerson).HasPrecision(18, 2);
        builder.Property(m => m.SpecialFoodInstructions).HasMaxLength(1000);
        builder.Property(m => m.AdditionalFoodItemsText).HasMaxLength(1000);
        builder.Property(m => m.ServiceRequirements).HasMaxLength(1000);

        builder.HasOne(m => m.Order)
            .WithMany(o => o.MealSchedules)
            .HasForeignKey(m => m.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.MenuPackage)
            .WithMany()
            .HasForeignKey(m => m.MenuPackageId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class OrderMenuItemConfiguration : IEntityTypeConfiguration<OrderMenuItem>
{
    public void Configure(EntityTypeBuilder<OrderMenuItem> builder)
    {
        builder.ToTable("OrderMenuItems");
        builder.HasKey(mi => new { mi.OrderMealScheduleId, mi.FoodItemId });
        builder.Property(mi => mi.Notes).HasMaxLength(300);

        builder.HasOne(mi => mi.OrderMealSchedule)
            .WithMany(m => m.SelectedFoodItems)
            .HasForeignKey(mi => mi.OrderMealScheduleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(mi => mi.FoodItem)
            .WithMany()
            .HasForeignKey(mi => mi.FoodItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderAdditionalServiceConfiguration : IEntityTypeConfiguration<OrderAdditionalService>
{
    public void Configure(EntityTypeBuilder<OrderAdditionalService> builder)
    {
        builder.ToTable("OrderAdditionalServices");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.ServiceName).HasMaxLength(150).IsRequired();
        builder.Property(s => s.Details).HasMaxLength(500);

        builder.HasOne(s => s.Order)
            .WithMany(o => o.AdditionalServices)
            .HasForeignKey(s => s.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("OrderStatusHistory");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Remarks).HasMaxLength(500);

        builder.HasOne(h => h.Order)
            .WithMany(o => o.StatusHistory)
            .HasForeignKey(h => h.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
