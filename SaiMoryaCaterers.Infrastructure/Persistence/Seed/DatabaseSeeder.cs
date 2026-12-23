using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SaiMoryaCaterers.Domain.Entities;
using SaiMoryaCaterers.Domain.Enums;

namespace SaiMoryaCaterers.Infrastructure.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, IPasswordHasher<User> passwordHasher, bool seedDemoData = false)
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
        await SeedIngredientsAndRecipesAsync(context);
        if (seedDemoData)
        {
            await SeedDemoScenariosAsync(context, passwordHasher);
        }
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

    private static async Task SeedIngredientsAndRecipesAsync(ApplicationDbContext context)
    {
        if (await context.Ingredients.AnyAsync())
        {
            return;
        }

        var rice = new Ingredient { Name = "Basmati Rice", MarathiName = "बासमती तांदूळ", Category = IngredientCategory.Rice, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 95m, AvailableStockQuantity = 10m, MinimumStockLevel = 20m };
        var oil = new Ingredient { Name = "Cooking Oil", MarathiName = "स्वयंपाकाचे तेल", Category = IngredientCategory.CookingOil, BaseUnit = MeasurementUnitType.Liter, PurchaseUnit = MeasurementUnitType.Liter, DefaultPurchaseRate = 145m, AvailableStockQuantity = 5m, MinimumStockLevel = 15m };
        var cumin = new Ingredient { Name = "Cumin Seeds (Jeera)", MarathiName = "जिरे", Category = IngredientCategory.Spices, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 380m, AvailableStockQuantity = 0.5m, MinimumStockLevel = 2m };
        var salt = new Ingredient { Name = "Salt", MarathiName = "मीठ", Category = IngredientCategory.Spices, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 25m, AvailableStockQuantity = 2m, MinimumStockLevel = 5m };
        var paneer = new Ingredient { Name = "Fresh Paneer", MarathiName = "पनीर", Category = IngredientCategory.DairyProducts, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 360m, AvailableStockQuantity = 0m, MinimumStockLevel = 5m };
        var toorDal = new Ingredient { Name = "Toor Dal", MarathiName = "तूर डाळ", Category = IngredientCategory.Pulses, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 150m, AvailableStockQuantity = 4m, MinimumStockLevel = 10m };
        var chanaDal = new Ingredient { Name = "Chana Dal", MarathiName = "हरभरा डाळ", Category = IngredientCategory.Pulses, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 95m, AvailableStockQuantity = 0m, MinimumStockLevel = 10m };
        var jaggery = new Ingredient { Name = "Jaggery (Gul)", MarathiName = "गूळ", Category = IngredientCategory.SugarAndSweets, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 65m, AvailableStockQuantity = 0m, MinimumStockLevel = 5m };
        var sugar = new Ingredient { Name = "Sugar", MarathiName = "साखर", Category = IngredientCategory.SugarAndSweets, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 44m, AvailableStockQuantity = 5m, MinimumStockLevel = 10m };
        var ghee = new Ingredient { Name = "Desi Ghee", MarathiName = "साजूक तूप", Category = IngredientCategory.DairyProducts, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 620m, AvailableStockQuantity = 1m, MinimumStockLevel = 3m };
        var besan = new Ingredient { Name = "Besan (Gram Flour)", MarathiName = "बेसन", Category = IngredientCategory.WheatAndFlour, BaseUnit = MeasurementUnitType.Kilogram, PurchaseUnit = MeasurementUnitType.Kilogram, DefaultPurchaseRate = 105m, AvailableStockQuantity = 0m, MinimumStockLevel = 5m };

        await context.Ingredients.AddRangeAsync(rice, oil, cumin, salt, paneer, toorDal, chanaDal, jaggery, sugar, ghee, besan);
        await context.SaveChangesAsync();

        var foodItems = await context.FoodItems.ToListAsync();
        var jeeraRice = foodItems.FirstOrDefault(f => f.Name == "Jeera Rice");
        var dalTadka = foodItems.FirstOrDefault(f => f.Name == "Dal Tadka");
        var puranPoli = foodItems.FirstOrDefault(f => f.Name == "Puran Poli");
        var paneerMasala = foodItems.FirstOrDefault(f => f.Name == "Paneer Butter Masala");
        var kothimbirVadi = foodItems.FirstOrDefault(f => f.Name == "Kothimbir Vadi");
        var gulabJamun = foodItems.FirstOrDefault(f => f.Name == "Gulab Jamun");

        var recipes = new List<Recipe>();
        if (jeeraRice is not null)
        {
            var r = new Recipe { FoodItemId = jeeraRice.Id, StandardServingCount = 100 };
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = rice.Id, RequiredQuantity = 12m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 2m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = oil.Id, RequiredQuantity = 1m, Unit = MeasurementUnitType.Liter, WastagePercentage = 0m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = cumin.Id, RequiredQuantity = 150m, Unit = MeasurementUnitType.Gram, WastagePercentage = 0m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = salt.Id, RequiredQuantity = 200m, Unit = MeasurementUnitType.Gram, WastagePercentage = 0m });
            recipes.Add(r);
        }
        if (dalTadka is not null)
        {
            var r = new Recipe { FoodItemId = dalTadka.Id, RecipeName = "Standard Dal Tadka", IsDefault = true, IsActive = true, StandardServingCount = 100 };
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = toorDal.Id, RequiredQuantity = 6m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 2m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = oil.Id, RequiredQuantity = 1.2m, Unit = MeasurementUnitType.Liter, WastagePercentage = 0m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = cumin.Id, RequiredQuantity = 100m, Unit = MeasurementUnitType.Gram, WastagePercentage = 0m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = salt.Id, RequiredQuantity = 250m, Unit = MeasurementUnitType.Gram, WastagePercentage = 0m });
            recipes.Add(r);

            var rSpecial = new Recipe { FoodItemId = dalTadka.Id, RecipeName = "Special Ghee Dal Tadka", IsDefault = false, IsActive = true, StandardServingCount = 100 };
            rSpecial.Ingredients.Add(new RecipeIngredient { RecipeId = rSpecial.Id, IngredientId = toorDal.Id, RequiredQuantity = 7m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 2m });
            rSpecial.Ingredients.Add(new RecipeIngredient { RecipeId = rSpecial.Id, IngredientId = ghee.Id, RequiredQuantity = 1.5m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 0m });
            rSpecial.Ingredients.Add(new RecipeIngredient { RecipeId = rSpecial.Id, IngredientId = cumin.Id, RequiredQuantity = 120m, Unit = MeasurementUnitType.Gram, WastagePercentage = 0m });
            rSpecial.Ingredients.Add(new RecipeIngredient { RecipeId = rSpecial.Id, IngredientId = salt.Id, RequiredQuantity = 250m, Unit = MeasurementUnitType.Gram, WastagePercentage = 0m });
            recipes.Add(rSpecial);
        }
        if (puranPoli is not null)
        {
            var r = new Recipe { FoodItemId = puranPoli.Id, StandardServingCount = 100 };
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = chanaDal.Id, RequiredQuantity = 5m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 3m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = jaggery.Id, RequiredQuantity = 5m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 2m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = ghee.Id, RequiredQuantity = 2m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 0m });
            recipes.Add(r);
        }
        if (paneerMasala is not null)
        {
            var r = new Recipe { FoodItemId = paneerMasala.Id, StandardServingCount = 100 };
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = paneer.Id, RequiredQuantity = 8m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 2m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = oil.Id, RequiredQuantity = 2m, Unit = MeasurementUnitType.Liter, WastagePercentage = 0m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = salt.Id, RequiredQuantity = 200m, Unit = MeasurementUnitType.Gram, WastagePercentage = 0m });
            recipes.Add(r);
        }
        if (kothimbirVadi is not null)
        {
            var r = new Recipe { FoodItemId = kothimbirVadi.Id, StandardServingCount = 100 };
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = besan.Id, RequiredQuantity = 4m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 3m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = oil.Id, RequiredQuantity = 2.5m, Unit = MeasurementUnitType.Liter, WastagePercentage = 5m });
            recipes.Add(r);
        }
        if (gulabJamun is not null)
        {
            var r = new Recipe { FoodItemId = gulabJamun.Id, StandardServingCount = 100 };
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = sugar.Id, RequiredQuantity = 6m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 2m });
            r.Ingredients.Add(new RecipeIngredient { RecipeId = r.Id, IngredientId = ghee.Id, RequiredQuantity = 2m, Unit = MeasurementUnitType.Kilogram, WastagePercentage = 0m });
            recipes.Add(r);
        }

        await context.Recipes.AddRangeAsync(recipes);
        await context.SaveChangesAsync();
    }

    private static async Task SeedDemoScenariosAsync(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
    {
        if (await context.CustomerProfiles.AnyAsync())
        {
            return;
        }

        var roles = await context.Roles.ToListAsync();
        var customerRole = roles.First(r => r.NormalizedName == UserRoleType.Customer.ToString().ToUpperInvariant());
        var managerRole = roles.First(r => r.NormalizedName == UserRoleType.Manager.ToString().ToUpperInvariant());
        var employeeRole = roles.First(r => r.NormalizedName == UserRoleType.Employee.ToString().ToUpperInvariant());

        var now = DateTime.UtcNow;

        // 1. Seed Manager
        var managerUser = new User
        {
            FirstName = "Rajesh",
            LastName = "Kulkarni",
            FullName = "Rajesh Kulkarni",
            Email = "manager@saimoryacaterers.com",
            NormalizedEmail = "MANAGER@SAIMORYACATERERS.COM",
            PrimaryMobile = "9822011101",
            WhatsAppNumber = "9822011101",
            Status = AccountStatus.Active
        };
        managerUser.PasswordHash = passwordHasher.HashPassword(managerUser, "Manager@123");
        await context.Users.AddAsync(managerUser);
        await context.UserRoles.AddAsync(new UserRole { UserId = managerUser.Id, RoleId = managerRole.Id, AssignedAtUtc = now });
        var managerProfile = new ManagerProfile
        {
            UserId = managerUser.Id,
            ManagerCode = "SMC-MGR-0001",
            Department = "Operations",
            JoiningDate = new DateOnly(2024, 1, 15),
            MonthlySalary = 45000m
        };
        await context.ManagerProfiles.AddAsync(managerProfile);

        // 2. Seed Employees
        var cookUser = new User
        {
            FirstName = "Suresh",
            LastName = "Pawar",
            FullName = "Suresh Pawar",
            Email = "cook@saimoryacaterers.com",
            NormalizedEmail = "COOK@SAIMORYACATERERS.COM",
            PrimaryMobile = "9822022201",
            WhatsAppNumber = "9822022201",
            Status = AccountStatus.Active
        };
        cookUser.PasswordHash = passwordHasher.HashPassword(cookUser, "Employee@123");
        await context.Users.AddAsync(cookUser);
        await context.UserRoles.AddAsync(new UserRole { UserId = cookUser.Id, RoleId = employeeRole.Id, AssignedAtUtc = now });
        await context.EmployeeProfiles.AddAsync(new EmployeeProfile
        {
            UserId = cookUser.Id,
            EmployeeCode = "SMC-EMP-0001",
            EmployeeType = EmployeeType.Permanent,
            SkillCategory = EmployeeSkillCategory.HeadCook,
            DefaultDailyRate = 1800m,
            DefaultOvertimeRate = 250m,
            Address = "Kothrud",
            VillageOrCity = "Pune",
            Taluka = "Haveli",
            District = "Pune",
            State = "Maharashtra",
            PinCode = "411038",
            JoiningDate = new DateOnly(2023, 6, 1)
        });

        var serverUser = new User
        {
            FirstName = "Mahesh",
            LastName = "Jadhav",
            FullName = "Mahesh Jadhav",
            Email = "server@saimoryacaterers.com",
            NormalizedEmail = "SERVER@SAIMORYACATERERS.COM",
            PrimaryMobile = "9822022202",
            WhatsAppNumber = "9822022202",
            Status = AccountStatus.Active
        };
        serverUser.PasswordHash = passwordHasher.HashPassword(serverUser, "Employee@123");
        await context.Users.AddAsync(serverUser);
        await context.UserRoles.AddAsync(new UserRole { UserId = serverUser.Id, RoleId = employeeRole.Id, AssignedAtUtc = now });
        await context.EmployeeProfiles.AddAsync(new EmployeeProfile
        {
            UserId = serverUser.Id,
            EmployeeCode = "SMC-EMP-0002",
            EmployeeType = EmployeeType.DailyWage,
            SkillCategory = EmployeeSkillCategory.Server,
            DefaultDailyRate = 800m,
            DefaultOvertimeRate = 120m,
            Address = "Shivajinagar",
            VillageOrCity = "Pune",
            Taluka = "Haveli",
            District = "Pune",
            State = "Maharashtra",
            PinCode = "411005",
            JoiningDate = new DateOnly(2025, 1, 10)
        });

        // 3. Seed Customers
        var cust1 = new User
        {
            FirstName = "Amit",
            LastName = "Deshmukh",
            FullName = "Amit Deshmukh",
            Email = "amit.deshmukh@example.com",
            NormalizedEmail = "AMIT.DESHMUKH@EXAMPLE.COM",
            PrimaryMobile = "9820011111",
            WhatsAppNumber = "9820011111",
            Status = AccountStatus.Active
        };
        cust1.PasswordHash = passwordHasher.HashPassword(cust1, "Customer@123");
        await context.Users.AddAsync(cust1);
        await context.UserRoles.AddAsync(new UserRole { UserId = cust1.Id, RoleId = customerRole.Id, AssignedAtUtc = now });
        var cp1 = new CustomerProfile
        {
            UserId = cust1.Id,
            CustomerCode = "SMC-CUST-0001",
            AddressLine1 = "12, Prabhat Road",
            VillageOrCity = "Pune",
            Taluka = "Haveli",
            District = "Pune",
            State = "Maharashtra",
            PinCode = "411004",
            RegistrationDateUtc = now
        };
        await context.CustomerProfiles.AddAsync(cp1);

        var cust2 = new User
        {
            FirstName = "Priya",
            LastName = "Patil",
            FullName = "Priya Patil",
            Email = "priya.patil@example.com",
            NormalizedEmail = "PRIYA.PATIL@EXAMPLE.COM",
            PrimaryMobile = "9820022222",
            WhatsAppNumber = "9820022222",
            Status = AccountStatus.Active
        };
        cust2.PasswordHash = passwordHasher.HashPassword(cust2, "Customer@123");
        await context.Users.AddAsync(cust2);
        await context.UserRoles.AddAsync(new UserRole { UserId = cust2.Id, RoleId = customerRole.Id, AssignedAtUtc = now });
        var cp2 = new CustomerProfile
        {
            UserId = cust2.Id,
            CustomerCode = "SMC-CUST-0002",
            AddressLine1 = "Powai Naka",
            VillageOrCity = "Satara",
            Taluka = "Satara",
            District = "Satara",
            State = "Maharashtra",
            PinCode = "415001",
            RegistrationDateUtc = now
        };
        await context.CustomerProfiles.AddAsync(cp2);

        var cust3 = new User
        {
            FirstName = "Rohan",
            LastName = "Joshi",
            FullName = "Rohan Joshi",
            Email = "rohan.joshi@example.com",
            NormalizedEmail = "ROHAN.JOSHI@EXAMPLE.COM",
            PrimaryMobile = "9820033333",
            WhatsAppNumber = "9820033333",
            Status = AccountStatus.Active
        };
        cust3.PasswordHash = passwordHasher.HashPassword(cust3, "Customer@123");
        await context.Users.AddAsync(cust3);
        await context.UserRoles.AddAsync(new UserRole { UserId = cust3.Id, RoleId = customerRole.Id, AssignedAtUtc = now });
        var cp3 = new CustomerProfile
        {
            UserId = cust3.Id,
            CustomerCode = "SMC-CUST-0003",
            AddressLine1 = "College Road",
            VillageOrCity = "Nashik",
            Taluka = "Nashik",
            District = "Nashik",
            State = "Maharashtra",
            PinCode = "422005",
            RegistrationDateUtc = now
        };
        await context.CustomerProfiles.AddAsync(cp3);

        await context.SaveChangesAsync();

        var functionTypes = await context.FunctionTypes.ToListAsync();
        var weddingType = functionTypes.First(f => f.Name == "Wedding");
        var engagementType = functionTypes.First(f => f.Name == "Engagement");
        var housewarmingType = functionTypes.First(f => f.Name == "Housewarming");
        var birthdayType = functionTypes.First(f => f.Name == "Birthday");
        var anniversaryType = functionTypes.First(f => f.Name == "Anniversary");
        var corporateType = functionTypes.First(f => f.Name == "Corporate event");

        var packages = await context.MenuPackages.ToListAsync();
        var basicPkg = packages.First(p => p.Name.Contains("Basic"));
        var weddingPkg = packages.First(p => p.Name.Contains("Wedding"));
        var foodItems = await context.FoodItems.ToListAsync();
        var jeeraRice = foodItems.First(f => f.Name == "Jeera Rice");
        var puranPoli = foodItems.First(f => f.Name == "Puran Poli");

        // 4. Seed Inquiries
        var inq1 = new Inquiry
        {
            InquiryNumber = "SMC-INQ-2026-0001",
            CustomerId = cp2.Id,
            FunctionName = "Patil Engagement Ceremony",
            FunctionTypeId = engagementType.Id,
            FunctionStartDate = new DateOnly(2027, 1, 18),
            FunctionEndDate = new DateOnly(2027, 1, 18),
            VenueName = "Sai Palace Hall",
            VenueAddress = "Station Road",
            VillageOrCity = "Satara",
            Taluka = "Satara",
            District = "Satara",
            State = "Maharashtra",
            PinCode = "415001",
            ContactPersonName = "Priya Patil",
            ContactMobile = "9820022222",
            ExpectedTotalGuests = 250,
            Status = InquiryStatus.NewInquiry
        };
        inq1.MealSchedules.Add(new InquiryMealSchedule
        {
            InquiryId = inq1.Id,
            MealDate = new DateOnly(2027, 1, 18),
            MealType = MealType.Lunch,
            ExpectedGuests = 250,
            MenuPackageId = basicPkg.Id,
            FoodTypePreference = FoodType.Vegetarian
        });
        inq1.AdditionalServices.Add(new InquiryAdditionalService { InquiryId = inq1.Id, ServiceName = "Catering staff" });
        inq1.AdditionalServices.Add(new InquiryAdditionalService { InquiryId = inq1.Id, ServiceName = "Tea & coffee counters" });

        var inq2 = new Inquiry
        {
            InquiryNumber = "SMC-INQ-2026-0002",
            CustomerId = cp3.Id,
            FunctionName = "Joshi Griha Pravesh",
            FunctionTypeId = housewarmingType.Id,
            FunctionStartDate = new DateOnly(2027, 1, 25),
            FunctionEndDate = new DateOnly(2027, 1, 25),
            VenueName = "Joshi Residence",
            VenueAddress = "College Road",
            VillageOrCity = "Nashik",
            Taluka = "Nashik",
            District = "Nashik",
            State = "Maharashtra",
            PinCode = "422005",
            ContactPersonName = "Rohan Joshi",
            ContactMobile = "9820033333",
            ExpectedTotalGuests = 180,
            Status = InquiryStatus.QuotationSent
        };
        inq2.MealSchedules.Add(new InquiryMealSchedule
        {
            InquiryId = inq2.Id,
            MealDate = new DateOnly(2027, 1, 25),
            MealType = MealType.Lunch,
            ExpectedGuests = 180,
            MenuPackageId = basicPkg.Id,
            FoodTypePreference = FoodType.Jain,
            RequiresJainFood = true
        });

        var inq3 = new Inquiry
        {
            InquiryNumber = "SMC-INQ-2026-0003",
            CustomerId = cp1.Id,
            FunctionName = "Deshmukh Royal Wedding",
            FunctionTypeId = weddingType.Id,
            FunctionStartDate = new DateOnly(2027, 2, 10),
            FunctionEndDate = new DateOnly(2027, 2, 11),
            VenueName = "Shubham Lawns",
            VenueAddress = "Karve Road",
            VillageOrCity = "Pune",
            Taluka = "Haveli",
            District = "Pune",
            State = "Maharashtra",
            PinCode = "411004",
            ContactPersonName = "Amit Deshmukh",
            ContactMobile = "9820011111",
            ExpectedTotalGuests = 600,
            Status = InquiryStatus.ConvertedToOrder
        };
        var inq3Breakfast = new InquiryMealSchedule
        {
            InquiryId = inq3.Id,
            MealDate = new DateOnly(2027, 2, 10),
            MealType = MealType.Breakfast,
            ExpectedGuests = 200,
            FoodTypePreference = FoodType.Vegetarian
        };
        var inq3Dinner = new InquiryMealSchedule
        {
            InquiryId = inq3.Id,
            MealDate = new DateOnly(2027, 2, 10),
            MealType = MealType.Dinner,
            ExpectedGuests = 500,
            MenuPackageId = weddingPkg.Id,
            FoodTypePreference = FoodType.Vegetarian
        };
        inq3Dinner.SelectedFoodItems.Add(new InquiryMealMenuItem { InquiryMealScheduleId = inq3Dinner.Id, FoodItemId = jeeraRice.Id });
        inq3Dinner.SelectedFoodItems.Add(new InquiryMealMenuItem { InquiryMealScheduleId = inq3Dinner.Id, FoodItemId = puranPoli.Id });
        inq3.MealSchedules.Add(inq3Breakfast);
        inq3.MealSchedules.Add(inq3Dinner);
        inq3.AdditionalServices.Add(new InquiryAdditionalService { InquiryId = inq3.Id, ServiceName = "Serving staff" });
        inq3.AdditionalServices.Add(new InquiryAdditionalService { InquiryId = inq3.Id, ServiceName = "Live food counters" });

        await context.Inquiries.AddRangeAsync(inq1, inq2, inq3);

        // 5. Seed Quotations
        var qt1 = new Quotation
        {
            QuotationNumber = "SMC-QT-2026-0001",
            Version = 1,
            CustomerId = cp3.Id,
            InquiryId = inq2.Id,
            QuotationDate = new DateOnly(2026, 12, 18),
            ValidUntilDate = new DateOnly(2027, 1, 10),
            Subtotal = 63000m,
            StaffCharges = 4000m,
            TransportationCharges = 2000m,
            FinalAmount = 69000m,
            RequiredAdvanceAmount = 25000m,
            TermsAndConditions = "50% advance on confirmation.",
            Status = QuotationStatus.Sent
        };
        qt1.Items.Add(new QuotationItem
        {
            QuotationId = qt1.Id,
            MealDate = new DateOnly(2027, 1, 25),
            MealType = MealType.Lunch,
            Description = "Housewarming Jain Lunch (Basic Maharashtrian Package)",
            MenuPackageId = basicPkg.Id,
            GuestCount = 180,
            RatePerPerson = 350m,
            LineTotal = 63000m
        });

        var qt2 = new Quotation
        {
            QuotationNumber = "SMC-QT-2026-0002",
            Version = 1,
            CustomerId = cp1.Id,
            InquiryId = inq3.Id,
            QuotationDate = new DateOnly(2026, 12, 15),
            ValidUntilDate = new DateOnly(2027, 1, 30),
            Subtotal = 365000m,
            StaffCharges = 15000m,
            TransportationCharges = 5000m,
            DiscountAmount = 10000m,
            FinalAmount = 375000m,
            RequiredAdvanceAmount = 150000m,
            TermsAndConditions = "50% advance on confirmation, balance on event day.",
            Status = QuotationStatus.Accepted
        };
        qt2.Items.Add(new QuotationItem
        {
            QuotationId = qt2.Id,
            MealDate = new DateOnly(2027, 2, 10),
            MealType = MealType.Breakfast,
            Description = "Day 1 Breakfast",
            GuestCount = 200,
            RatePerPerson = 200m,
            LineTotal = 40000m
        });
        qt2.Items.Add(new QuotationItem
        {
            QuotationId = qt2.Id,
            MealDate = new DateOnly(2027, 2, 10),
            MealType = MealType.Dinner,
            Description = "Day 1 Wedding Dinner (Wedding Special Package)",
            MenuPackageId = weddingPkg.Id,
            GuestCount = 500,
            RatePerPerson = 650m,
            LineTotal = 325000m
        });

        var qt3 = new Quotation
        {
            QuotationNumber = "SMC-QT-2026-0003",
            Version = 1,
            CustomerId = cp2.Id,
            InquiryId = inq1.Id,
            QuotationDate = new DateOnly(2026, 12, 20),
            ValidUntilDate = new DateOnly(2027, 1, 5),
            Subtotal = 87500m,
            StaffCharges = 5000m,
            FinalAmount = 92500m,
            RequiredAdvanceAmount = 30000m,
            Status = QuotationStatus.Draft
        };
        qt3.Items.Add(new QuotationItem
        {
            QuotationId = qt3.Id,
            MealDate = new DateOnly(2027, 1, 18),
            MealType = MealType.Lunch,
            Description = "Engagement Lunch",
            MenuPackageId = basicPkg.Id,
            GuestCount = 250,
            RatePerPerson = 350m,
            LineTotal = 87500m
        });

        await context.Quotations.AddRangeAsync(qt1, qt2, qt3);

        // 6. Seed Orders (Confirmed, Tentative, Completed, Cancelled)
        var ord1 = new Order
        {
            OrderNumber = "SMC-ORD-2026-0001",
            CustomerId = cp1.Id,
            InquiryId = inq3.Id,
            QuotationId = qt2.Id,
            AssignedManagerId = managerProfile.Id,
            FunctionName = "Deshmukh Royal Wedding",
            FunctionTypeId = weddingType.Id,
            FunctionStartDate = new DateOnly(2027, 2, 10),
            FunctionEndDate = new DateOnly(2027, 2, 11),
            VenueName = "Shubham Lawns",
            VenueAddress = "Karve Road",
            VillageOrCity = "Pune",
            Taluka = "Haveli",
            District = "Pune",
            State = "Maharashtra",
            PinCode = "411004",
            ContactPersonName = "Amit Deshmukh",
            ContactMobile = "9820011111",
            ExpectedTotalGuests = 600,
            Subtotal = 365000m,
            DiscountAmount = 10000m,
            TotalAmount = 375000m,
            RequiredAdvanceAmount = 150000m,
            OrderStatus = OrderStatus.Confirmed,
            PaymentStatus = OrderPaymentStatus.PartiallyPaid
        };
        var ord1Meal = new OrderMealSchedule
        {
            OrderId = ord1.Id,
            MealDate = new DateOnly(2027, 2, 10),
            MealType = MealType.Dinner,
            ExpectedGuests = 500,
            MenuPackageId = weddingPkg.Id,
            RatePerPerson = 650m,
            FoodTypePreference = FoodType.Vegetarian
        };
        ord1Meal.SelectedFoodItems.Add(new OrderMenuItem { OrderMealScheduleId = ord1Meal.Id, FoodItemId = jeeraRice.Id });
        ord1Meal.SelectedFoodItems.Add(new OrderMenuItem { OrderMealScheduleId = ord1Meal.Id, FoodItemId = puranPoli.Id });
        ord1.MealSchedules.Add(ord1Meal);
        ord1.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = ord1.Id,
            PreviousStatus = OrderStatus.Tentative,
            NewStatus = OrderStatus.Confirmed,
            Remarks = "Booking advance received",
            ChangedAtUtc = now
        });

        var ord2 = new Order
        {
            OrderNumber = "SMC-ORD-2026-0002",
            CustomerId = cp2.Id,
            FunctionName = "Patil Family Birthday",
            FunctionTypeId = birthdayType.Id,
            FunctionStartDate = new DateOnly(2027, 1, 28),
            FunctionEndDate = new DateOnly(2027, 1, 28),
            VenueName = "Hotel Rajtara",
            VenueAddress = "NH4 Highway",
            VillageOrCity = "Satara",
            Taluka = "Satara",
            District = "Satara",
            State = "Maharashtra",
            PinCode = "415001",
            ContactPersonName = "Priya Patil",
            ContactMobile = "9820022222",
            ExpectedTotalGuests = 150,
            Subtotal = 52500m,
            TotalAmount = 52500m,
            RequiredAdvanceAmount = 20000m,
            OrderStatus = OrderStatus.Tentative,
            PaymentStatus = OrderPaymentStatus.Unpaid
        };

        var ord3 = new Order
        {
            OrderNumber = "SMC-ORD-2026-0003",
            CustomerId = cp3.Id,
            FunctionName = "Joshi 25th Anniversary",
            FunctionTypeId = anniversaryType.Id,
            FunctionStartDate = new DateOnly(2026, 12, 5),
            FunctionEndDate = new DateOnly(2026, 12, 5),
            VenueName = "Emerald Banquet",
            VenueAddress = "Gangapur Road",
            VillageOrCity = "Nashik",
            Taluka = "Nashik",
            District = "Nashik",
            State = "Maharashtra",
            PinCode = "422013",
            ContactPersonName = "Rohan Joshi",
            ContactMobile = "9820033333",
            ExpectedTotalGuests = 120,
            Subtotal = 48000m,
            TotalAmount = 48000m,
            RequiredAdvanceAmount = 15000m,
            OrderStatus = OrderStatus.Completed,
            PaymentStatus = OrderPaymentStatus.FullyPaid
        };

        var ord4 = new Order
        {
            OrderNumber = "SMC-ORD-2026-0004",
            CustomerId = cp1.Id,
            FunctionName = "TechMeet Corporate Lunch",
            FunctionTypeId = corporateType.Id,
            FunctionStartDate = new DateOnly(2026, 12, 12),
            FunctionEndDate = new DateOnly(2026, 12, 12),
            VenueName = "Hinjewadi IT Park",
            VenueAddress = "Phase 2",
            VillageOrCity = "Pune",
            Taluka = "Mulshi",
            District = "Pune",
            State = "Maharashtra",
            PinCode = "411057",
            ContactPersonName = "Amit Deshmukh",
            ContactMobile = "9820011111",
            ExpectedTotalGuests = 100,
            Subtotal = 35000m,
            TotalAmount = 35000m,
            OrderStatus = OrderStatus.Cancelled,
            PaymentStatus = OrderPaymentStatus.Refunded,
            CancellationReason = "Event postponed by client"
        };

        await context.Orders.AddRangeAsync(ord1, ord2, ord3, ord4);
        await context.SaveChangesAsync();
    }
}
