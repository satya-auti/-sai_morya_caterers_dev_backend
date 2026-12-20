using FluentValidation;
using SaiMoryaCaterers.Application.DTOs.Inquiries;
using SaiMoryaCaterers.Application.DTOs.Menus;

namespace SaiMoryaCaterers.Application.Validators;

public sealed class SaveFunctionTypeRequestValidator : AbstractValidator<SaveFunctionTypeRequest>
{
    public SaveFunctionTypeRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class SaveMenuCategoryRequestValidator : AbstractValidator<SaveMenuCategoryRequest>
{
    public SaveMenuCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class SaveFoodItemRequestValidator : AbstractValidator<SaveFoodItemRequest>
{
    public SaveFoodItemRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.MenuCategoryId).NotEmpty();
        RuleFor(x => x.FoodType).IsInEnum();
    }
}

public sealed class SaveMenuPackageRequestValidator : AbstractValidator<SaveMenuPackageRequest>
{
    public SaveMenuPackageRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PackageCategory).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PricePerPerson).GreaterThan(0);
        RuleFor(x => x.MinGuestCount).GreaterThan(0);
        RuleFor(x => x.AdditionalCharges).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateInquiryRequestValidator : AbstractValidator<CreateInquiryRequest>
{
    public CreateInquiryRequestValidator()
    {
        RuleFor(x => x.FunctionName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.FunctionTypeId).NotEmpty();
        RuleFor(x => x.FunctionEndDate).GreaterThanOrEqualTo(x => x.FunctionStartDate)
            .WithMessage("Function end date cannot be before start date.");
        RuleFor(x => x.VenueName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.VenueAddress).NotEmpty().MaximumLength(500);
        RuleFor(x => x.VillageOrCity).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Taluka).NotEmpty().MaximumLength(120);
        RuleFor(x => x.District).NotEmpty().MaximumLength(120);
        RuleFor(x => x.State).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PinCode).NotEmpty().Matches(@"^\d{6}$");
        RuleFor(x => x.ContactPersonName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ContactMobile).NotEmpty().Matches(@"^[6-9]\d{9}$");
        RuleFor(x => x.ExpectedTotalGuests).GreaterThan(0);
        RuleFor(x => x.MealSchedules).NotEmpty().WithMessage("At least one meal schedule is required.");

        RuleForEach(x => x.MealSchedules).ChildRules(meal =>
        {
            meal.RuleFor(m => m.ExpectedGuests).GreaterThan(0);
            meal.RuleFor(m => m.MealType).IsInEnum();
            meal.RuleFor(m => m.FoodTypePreference).IsInEnum();
        });
    }
}
