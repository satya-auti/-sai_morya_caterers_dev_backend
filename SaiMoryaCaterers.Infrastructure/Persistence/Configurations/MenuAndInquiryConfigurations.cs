using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaiMoryaCaterers.Domain.Entities;

namespace SaiMoryaCaterers.Infrastructure.Persistence.Configurations;

public class FunctionTypeConfiguration : IEntityTypeConfiguration<FunctionType>
{
    public void Configure(EntityTypeBuilder<FunctionType> builder)
    {
        builder.ToTable("FunctionTypes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}

public class MenuCategoryConfiguration : IEntityTypeConfiguration<MenuCategory>
{
    public void Configure(EntityTypeBuilder<MenuCategory> builder)
    {
        builder.ToTable("MenuCategories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => x.DisplayOrder);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class FoodItemConfiguration : IEntityTypeConfiguration<FoodItem>
{
    public void Configure(EntityTypeBuilder<FoodItem> builder)
    {
        builder.ToTable("FoodItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MarathiName).HasMaxLength(150);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.SuitableMealTypes).HasMaxLength(250);
        builder.Property(x => x.PreparationNotes).HasMaxLength(500);
        builder.Property(x => x.ImageUrl).HasMaxLength(500);

        builder.HasOne(x => x.MenuCategory)
            .WithMany(c => c.FoodItems)
            .HasForeignKey(x => x.MenuCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.MenuCategoryId);
        builder.HasIndex(x => x.FoodType);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class MenuPackageConfiguration : IEntityTypeConfiguration<MenuPackage>
{
    public void Configure(EntityTypeBuilder<MenuPackage> builder)
    {
        builder.ToTable("MenuPackages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.PackageCategory).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PricePerPerson).HasPrecision(18, 2);
        builder.Property(x => x.AdditionalCharges).HasPrecision(18, 2);
        builder.Property(x => x.ImageUrl).HasMaxLength(500);

        builder.HasOne(x => x.FunctionType)
            .WithMany()
            .HasForeignKey(x => x.FunctionTypeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class MenuPackageItemConfiguration : IEntityTypeConfiguration<MenuPackageItem>
{
    public void Configure(EntityTypeBuilder<MenuPackageItem> builder)
    {
        builder.ToTable("MenuPackageItems");
        builder.HasKey(x => new { x.MenuPackageId, x.FoodItemId });

        builder.HasOne(x => x.MenuPackage)
            .WithMany(p => p.PackageItems)
            .HasForeignKey(x => x.MenuPackageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.FoodItem)
            .WithMany(f => f.MenuPackageItems)
            .HasForeignKey(x => x.FoodItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class InquiryConfiguration : IEntityTypeConfiguration<Inquiry>
{
    public void Configure(EntityTypeBuilder<Inquiry> builder)
    {
        builder.ToTable("Inquiries");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.InquiryNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.FunctionName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.VenueName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.VenueAddress).HasMaxLength(500).IsRequired();
        builder.Property(x => x.VillageOrCity).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Taluka).HasMaxLength(120).IsRequired();
        builder.Property(x => x.District).HasMaxLength(120).IsRequired();
        builder.Property(x => x.State).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PinCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.GoogleMapsLink).HasMaxLength(500);
        builder.Property(x => x.ContactPersonName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ContactMobile).HasMaxLength(20).IsRequired();
        builder.Property(x => x.AlternateContactNumber).HasMaxLength(20);
        builder.Property(x => x.SpecialRequirements).HasMaxLength(1000);
        builder.Property(x => x.AdditionalNotes).HasMaxLength(1000);
        builder.Property(x => x.InternalNotes).HasMaxLength(2000);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => x.InquiryNumber).IsUnique();
        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.FunctionStartDate);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FunctionType)
            .WithMany()
            .HasForeignKey(x => x.FunctionTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class InquiryMealScheduleConfiguration : IEntityTypeConfiguration<InquiryMealSchedule>
{
    public void Configure(EntityTypeBuilder<InquiryMealSchedule> builder)
    {
        builder.ToTable("InquiryMealSchedules");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SpecialFoodInstructions).HasMaxLength(1000);
        builder.Property(x => x.AdditionalFoodItemsText).HasMaxLength(1000);
        builder.Property(x => x.ServiceRequirements).HasMaxLength(1000);

        builder.HasOne(x => x.Inquiry)
            .WithMany(i => i.MealSchedules)
            .HasForeignKey(x => x.InquiryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.MenuPackage)
            .WithMany()
            .HasForeignKey(x => x.MenuPackageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new { x.InquiryId, x.MealDate });
    }
}

public class InquiryMealMenuItemConfiguration : IEntityTypeConfiguration<InquiryMealMenuItem>
{
    public void Configure(EntityTypeBuilder<InquiryMealMenuItem> builder)
    {
        builder.ToTable("InquiryMealMenuItems");
        builder.HasKey(x => new { x.InquiryMealScheduleId, x.FoodItemId });

        builder.Property(x => x.Notes).HasMaxLength(300);

        builder.HasOne(x => x.InquiryMealSchedule)
            .WithMany(m => m.SelectedFoodItems)
            .HasForeignKey(x => x.InquiryMealScheduleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.FoodItem)
            .WithMany()
            .HasForeignKey(x => x.FoodItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class InquiryAdditionalServiceConfiguration : IEntityTypeConfiguration<InquiryAdditionalService>
{
    public void Configure(EntityTypeBuilder<InquiryAdditionalService> builder)
    {
        builder.ToTable("InquiryAdditionalServices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ServiceName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Details).HasMaxLength(500);

        builder.HasOne(x => x.Inquiry)
            .WithMany(i => i.AdditionalServices)
            .HasForeignKey(x => x.InquiryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
