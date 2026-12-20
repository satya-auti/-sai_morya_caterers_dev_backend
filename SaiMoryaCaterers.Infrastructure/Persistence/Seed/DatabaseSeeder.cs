using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Infrastructure.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
    {
        var roleDefinitions = new[]
        {
            (Name: UserRoleType.Customer.ToString(), Description: "Catering customer who submits inquiries and tracks orders"),
            (Name: UserRoleType.Manager.ToString(), Description: "Operations manager handling inquiries, quotations, and assignments"),
            (Name: UserRoleType.Employee.ToString(), Description: "Catering staff member viewing assignments, attendance, and payments"),
            (Name: UserRoleType.Admin.ToString(), Description: "System administrator with full access to all modules")
        };

        var existingRoles = await context.Roles.ToListAsync();
        foreach (var (name, description) in roleDefinitions)
        {
            var normalized = name.ToUpperInvariant();
            if (!existingRoles.Any(r => r.NormalizedName == normalized))
            {
                var role = new Role
                {
                    Name = name,
                    NormalizedName = normalized,
                    Description = description
                };
                await context.Roles.AddAsync(role);
                existingRoles.Add(role);
            }
        }

        await context.SaveChangesAsync();

        const string defaultAdminEmail = "admin@saimoryacaterers.com";
        var normalizedAdminEmail = defaultAdminEmail.ToUpperInvariant();

        var adminExists = await context.Users.IgnoreQueryFilters()
            .AnyAsync(u => u.NormalizedEmail == normalizedAdminEmail);

        if (!adminExists)
        {
            var adminRole = existingRoles.First(r => r.NormalizedName == UserRoleType.Admin.ToString().ToUpperInvariant());
            var adminUser = new User
            {
                FirstName = "Sai Morya",
                LastName = "Admin",
                FullName = "Sai Morya Admin",
                Email = defaultAdminEmail,
                NormalizedEmail = normalizedAdminEmail,
                PrimaryMobile = "9876543210",
                WhatsAppNumber = "9876543210",
                Status = AccountStatus.Active
            };
            adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, "Admin@123");

            await context.Users.AddAsync(adminUser);
            await context.UserRoles.AddAsync(new UserRole
            {
                UserId = adminUser.Id,
                RoleId = adminRole.Id,
                AssignedAtUtc = DateTime.UtcNow
            });

            await context.SaveChangesAsync();
        }

        await SeedFunctionTypesAsync(context);
        await SeedSampleMenuAsync(context);
    }

    private static async Task SeedFunctionTypesAsync(ApplicationDbContext context)
    {
        if (await context.FunctionTypes.AnyAsync())
        {
            return;
        }

        var names = new[]
        {
            "Wedding", "Engagement", "Birthday", "Reception", "Haldi", "Mehendi",
            "Housewarming", "Religious function", "Corporate event", "Naming ceremony",
            "Anniversary", "Festival", "Other"
        };

        var order = 1;
        foreach (var name in names)
        {
            await context.FunctionTypes.AddAsync(new FunctionType
            {
                Name = name,
                DisplayOrder = order++,
                IsActive = true
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedSampleMenuAsync(ApplicationDbContext context)
    {
        if (await context.MenuCategories.AnyAsync())
        {
            return;
        }

        var starters = new MenuCategory { Name = "Starters & Farsan", Description = "Traditional welcome snacks and farsan", DisplayOrder = 1, IsActive = true };
        var mainCourse = new MenuCategory { Name = "Main Course & Bhaji", Description = "Paneer, seasonal vegetables, and dals", DisplayOrder = 2, IsActive = true };
        var riceAndBread = new MenuCategory { Name = "Rice & Indian Breads", Description = "Pulao, Jeera Rice, Puri, Chapati", DisplayOrder = 3, IsActive = true };
        var sweets = new MenuCategory { Name = "Sweets & Desserts", Description = "Traditional Maharashtrian and Indian sweets", DisplayOrder = 4, IsActive = true };

        await context.MenuCategories.AddRangeAsync(starters, mainCourse, riceAndBread, sweets);

        var kothimbirVadi = new FoodItem { Name = "Kothimbir Vadi", MarathiName = "कोथिंबीर वडी", MenuCategoryId = starters.Id, FoodType = FoodType.Vegetarian, SuitableMealTypes = "Breakfast,Lunch,EveningSnacks,Dinner", IsActive = true };
        var batataVada = new FoodItem { Name = "Batata Vada", MarathiName = "बटाटा वडा", MenuCategoryId = starters.Id, FoodType = FoodType.Vegetarian, SuitableMealTypes = "MorningTea,Breakfast,EveningSnacks", IsActive = true };
        var paneerMasala = new FoodItem { Name = "Paneer Butter Masala", MarathiName = "पनीर बटर मसाला", MenuCategoryId = mainCourse.Id, FoodType = FoodType.Vegetarian, SuitableMealTypes = "Lunch,Dinner", IsActive = true };
        var dalTadka = new FoodItem { Name = "Dal Tadka", MarathiName = "डाळ तडका", MenuCategoryId = mainCourse.Id, FoodType = FoodType.Jain, SuitableMealTypes = "Lunch,Dinner", IsActive = true };
        var jeeraRice = new FoodItem { Name = "Jeera Rice", MarathiName = "जिरा राईस", MenuCategoryId = riceAndBread.Id, FoodType = FoodType.Jain, SuitableMealTypes = "Lunch,Dinner", IsActive = true };
        var masalaPuri = new FoodItem { Name = "Tawa Chapati & Puri", MarathiName = "चपाती आणि पुरी", MenuCategoryId = riceAndBread.Id, FoodType = FoodType.Vegetarian, SuitableMealTypes = "Lunch,Dinner", IsActive = true };
        var puranPoli = new FoodItem { Name = "Puran Poli", MarathiName = "पुरण पोळी", MenuCategoryId = sweets.Id, FoodType = FoodType.Vegetarian, SuitableMealTypes = "Lunch,Dinner", IsActive = true };
        var gulabJamun = new FoodItem { Name = "Gulab Jamun", MarathiName = "गुलाब जामुन", MenuCategoryId = sweets.Id, FoodType = FoodType.Vegetarian, SuitableMealTypes = "Lunch,Dinner", IsActive = true };

        await context.FoodItems.AddRangeAsync(kothimbirVadi, batataVada, paneerMasala, dalTadka, jeeraRice, masalaPuri, puranPoli, gulabJamun);

        var basicPkg = new MenuPackage
        {
            Name = "Basic Maharashtrian Package",
            Description = "Classic Maharashtrian thali with farsan, bhaji, dal, rice, roti, and one sweet.",
            PackageCategory = "Traditional Vegetarian",
            PricePerPerson = 350m,
            MinGuestCount = 50,
            IsActive = true
        };

        var weddingPkg = new MenuPackage
        {
            Name = "Wedding Special Package",
            Description = "Grand celebration menu with starters, rich curries, Puran Poli, and Gulab Jamun.",
            PackageCategory = "Wedding",
            PricePerPerson = 650m,
            MinGuestCount = 100,
            IsActive = true
        };

        await context.MenuPackages.AddRangeAsync(basicPkg, weddingPkg);
        await context.MenuPackageItems.AddRangeAsync(
            new MenuPackageItem { MenuPackageId = basicPkg.Id, FoodItemId = kothimbirVadi.Id, DisplayOrder = 1 },
            new MenuPackageItem { MenuPackageId = basicPkg.Id, FoodItemId = dalTadka.Id, DisplayOrder = 2 },
            new MenuPackageItem { MenuPackageId = basicPkg.Id, FoodItemId = jeeraRice.Id, DisplayOrder = 3 },
            new MenuPackageItem { MenuPackageId = basicPkg.Id, FoodItemId = masalaPuri.Id, DisplayOrder = 4 },
            new MenuPackageItem { MenuPackageId = basicPkg.Id, FoodItemId = gulabJamun.Id, DisplayOrder = 5 },
            new MenuPackageItem { MenuPackageId = weddingPkg.Id, FoodItemId = kothimbirVadi.Id, DisplayOrder = 1 },
            new MenuPackageItem { MenuPackageId = weddingPkg.Id, FoodItemId = paneerMasala.Id, DisplayOrder = 2 },
            new MenuPackageItem { MenuPackageId = weddingPkg.Id, FoodItemId = dalTadka.Id, DisplayOrder = 3 },
            new MenuPackageItem { MenuPackageId = weddingPkg.Id, FoodItemId = jeeraRice.Id, DisplayOrder = 4 },
            new MenuPackageItem { MenuPackageId = weddingPkg.Id, FoodItemId = puranPoli.Id, DisplayOrder = 5 },
            new MenuPackageItem { MenuPackageId = weddingPkg.Id, FoodItemId = gulabJamun.Id, DisplayOrder = 6 }
        );

        await context.SaveChangesAsync();
    }
}
