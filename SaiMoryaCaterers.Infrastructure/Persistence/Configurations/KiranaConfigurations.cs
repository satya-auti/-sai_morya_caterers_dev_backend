using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaiMoryaCaterers.Domain.Entities;

namespace SaiMoryaCaterers.Infrastructure.Persistence.Configurations;

public class MeasurementUnitConfiguration : IEntityTypeConfiguration<MeasurementUnit>
{
    public void Configure(EntityTypeBuilder<MeasurementUnit> builder)
    {
        builder.ToTable("MeasurementUnits");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Symbol).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ConversionFactorToBase).HasPrecision(18, 6);
        builder.HasIndex(x => x.UnitType).IsUnique();
    }
}

public class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        builder.ToTable("Ingredients");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MarathiName).HasMaxLength(150);
        builder.Property(x => x.UnitConversionFactor).HasPrecision(18, 4);
        builder.Property(x => x.DefaultPurchaseRate).HasPrecision(18, 2);
        builder.Property(x => x.DefaultSupplierName).HasMaxLength(150);
        builder.Property(x => x.MinimumStockLevel).HasPrecision(18, 3);
        builder.Property(x => x.AvailableStockQuantity).HasPrecision(18, 3);

        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.Category);
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("Recipes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RecipeName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.PreparationNotes).HasMaxLength(1000);
        builder.HasIndex(x => x.FoodItemId);

        builder.HasOne(x => x.FoodItem)
            .WithMany()
            .HasForeignKey(x => x.FoodItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RecipeIngredientConfiguration : IEntityTypeConfiguration<RecipeIngredient>
{
    public void Configure(EntityTypeBuilder<RecipeIngredient> builder)
    {
        builder.ToTable("RecipeIngredients");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequiredQuantity).HasPrecision(18, 3);
        builder.Property(x => x.WastagePercentage).HasPrecision(5, 2);
        builder.Property(x => x.Notes).HasMaxLength(300);

        builder.HasOne(x => x.Recipe)
            .WithMany(r => r.Ingredients)
            .HasForeignKey(x => x.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Ingredient)
            .WithMany()
            .HasForeignKey(x => x.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class KiranaListConfiguration : IEntityTypeConfiguration<KiranaList>
{
    public void Configure(EntityTypeBuilder<KiranaList> builder)
    {
        builder.ToTable("KiranaLists");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TotalEstimatedCost).HasPrecision(18, 2);
        builder.Property(x => x.TotalActualCost).HasPrecision(18, 2);
        builder.HasIndex(x => x.OrderId).IsUnique();

        builder.HasOne(x => x.Order)
            .WithMany()
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class KiranaListItemConfiguration : IEntityTypeConfiguration<KiranaListItem>
{
    public void Configure(EntityTypeBuilder<KiranaListItem> builder)
    {
        builder.ToTable("KiranaListItems");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.IngredientName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MarathiName).HasMaxLength(150);
        builder.Property(x => x.CalculatedQuantity).HasPrecision(18, 3);
        builder.Property(x => x.AdditionalQuantity).HasPrecision(18, 3);
        builder.Property(x => x.FinalRequiredQuantity).HasPrecision(18, 3);
        builder.Property(x => x.AvailableStock).HasPrecision(18, 3);
        builder.Property(x => x.PurchaseQuantity).HasPrecision(18, 3);
        builder.Property(x => x.EstimatedUnitRate).HasPrecision(18, 2);
        builder.Property(x => x.ActualUnitRate).HasPrecision(18, 2);
        builder.Property(x => x.EstimatedTotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.ActualTotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.SupplierName).HasMaxLength(150);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasOne(x => x.KiranaList)
            .WithMany(k => k.Items)
            .HasForeignKey(x => x.KiranaListId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Ingredient)
            .WithMany()
            .HasForeignKey(x => x.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class KiranaListVersionConfiguration : IEntityTypeConfiguration<KiranaListVersion>
{
    public void Configure(EntityTypeBuilder<KiranaListVersion> builder)
    {
        builder.ToTable("KiranaListVersions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasOne(x => x.KiranaList)
            .WithMany(k => k.Versions)
            .HasForeignKey(x => x.KiranaListId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
