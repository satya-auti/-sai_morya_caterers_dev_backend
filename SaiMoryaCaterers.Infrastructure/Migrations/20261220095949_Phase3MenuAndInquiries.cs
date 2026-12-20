using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaiMoryaCaterers.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase3MenuAndInquiries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FunctionTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FunctionTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MenuCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Inquiries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InquiryNumber = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    FunctionName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FunctionTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    FunctionStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FunctionEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FunctionStartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    FunctionEndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    VenueName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    VenueAddress = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    VillageOrCity = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Taluka = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    District = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    State = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PinCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    GoogleMapsLink = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ContactPersonName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ContactMobile = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AlternateContactNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ExpectedTotalGuests = table.Column<int>(type: "integer", nullable: false),
                    SpecialRequirements = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    AdditionalNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    InternalNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inquiries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Inquiries_CustomerProfiles_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "CustomerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Inquiries_FunctionTypes_FunctionTypeId",
                        column: x => x.FunctionTypeId,
                        principalTable: "FunctionTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MenuPackages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PackageCategory = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FunctionTypeId = table.Column<Guid>(type: "uuid", nullable: true),
                    PricePerPerson = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    MinGuestCount = table.Column<int>(type: "integer", nullable: false),
                    MaxGuestCount = table.Column<int>(type: "integer", nullable: true),
                    AdditionalCharges = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuPackages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuPackages_FunctionTypes_FunctionTypeId",
                        column: x => x.FunctionTypeId,
                        principalTable: "FunctionTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "FoodItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    MarathiName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    MenuCategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FoodType = table.Column<int>(type: "integer", nullable: false),
                    SuitableMealTypes = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    PreparationNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FoodItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FoodItems_MenuCategories_MenuCategoryId",
                        column: x => x.MenuCategoryId,
                        principalTable: "MenuCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InquiryAdditionalServices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InquiryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Details = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InquiryAdditionalServices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InquiryAdditionalServices_Inquiries_InquiryId",
                        column: x => x.InquiryId,
                        principalTable: "Inquiries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InquiryMealSchedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InquiryId = table.Column<Guid>(type: "uuid", nullable: false),
                    MealDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MealType = table.Column<int>(type: "integer", nullable: false),
                    MealStartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    MealEndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    ExpectedGuests = table.Column<int>(type: "integer", nullable: false),
                    MenuPackageId = table.Column<Guid>(type: "uuid", nullable: true),
                    FoodTypePreference = table.Column<int>(type: "integer", nullable: false),
                    RequiresJainFood = table.Column<bool>(type: "boolean", nullable: false),
                    RequiresFastingFood = table.Column<bool>(type: "boolean", nullable: false),
                    SpecialFoodInstructions = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    AdditionalFoodItemsText = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ServiceRequirements = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InquiryMealSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InquiryMealSchedules_Inquiries_InquiryId",
                        column: x => x.InquiryId,
                        principalTable: "Inquiries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InquiryMealSchedules_MenuPackages_MenuPackageId",
                        column: x => x.MenuPackageId,
                        principalTable: "MenuPackages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "MenuPackageItems",
                columns: table => new
                {
                    MenuPackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    FoodItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuPackageItems", x => new { x.MenuPackageId, x.FoodItemId });
                    table.ForeignKey(
                        name: "FK_MenuPackageItems_FoodItems_FoodItemId",
                        column: x => x.FoodItemId,
                        principalTable: "FoodItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MenuPackageItems_MenuPackages_MenuPackageId",
                        column: x => x.MenuPackageId,
                        principalTable: "MenuPackages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InquiryMealMenuItems",
                columns: table => new
                {
                    InquiryMealScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    FoodItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Notes = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InquiryMealMenuItems", x => new { x.InquiryMealScheduleId, x.FoodItemId });
                    table.ForeignKey(
                        name: "FK_InquiryMealMenuItems_FoodItems_FoodItemId",
                        column: x => x.FoodItemId,
                        principalTable: "FoodItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InquiryMealMenuItems_InquiryMealSchedules_InquiryMealSchedu~",
                        column: x => x.InquiryMealScheduleId,
                        principalTable: "InquiryMealSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FoodItems_FoodType",
                table: "FoodItems",
                column: "FoodType");

            migrationBuilder.CreateIndex(
                name: "IX_FoodItems_MenuCategoryId",
                table: "FoodItems",
                column: "MenuCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_FunctionTypes_Name",
                table: "FunctionTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_CustomerId",
                table: "Inquiries",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_FunctionStartDate",
                table: "Inquiries",
                column: "FunctionStartDate");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_FunctionTypeId",
                table: "Inquiries",
                column: "FunctionTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_InquiryNumber",
                table: "Inquiries",
                column: "InquiryNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Inquiries_Status",
                table: "Inquiries",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_InquiryAdditionalServices_InquiryId",
                table: "InquiryAdditionalServices",
                column: "InquiryId");

            migrationBuilder.CreateIndex(
                name: "IX_InquiryMealMenuItems_FoodItemId",
                table: "InquiryMealMenuItems",
                column: "FoodItemId");

            migrationBuilder.CreateIndex(
                name: "IX_InquiryMealSchedules_InquiryId_MealDate",
                table: "InquiryMealSchedules",
                columns: new[] { "InquiryId", "MealDate" });

            migrationBuilder.CreateIndex(
                name: "IX_InquiryMealSchedules_MenuPackageId",
                table: "InquiryMealSchedules",
                column: "MenuPackageId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategories_DisplayOrder",
                table: "MenuCategories",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_MenuPackageItems_FoodItemId",
                table: "MenuPackageItems",
                column: "FoodItemId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuPackages_FunctionTypeId",
                table: "MenuPackages",
                column: "FunctionTypeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InquiryAdditionalServices");

            migrationBuilder.DropTable(
                name: "InquiryMealMenuItems");

            migrationBuilder.DropTable(
                name: "MenuPackageItems");

            migrationBuilder.DropTable(
                name: "InquiryMealSchedules");

            migrationBuilder.DropTable(
                name: "FoodItems");

            migrationBuilder.DropTable(
                name: "Inquiries");

            migrationBuilder.DropTable(
                name: "MenuPackages");

            migrationBuilder.DropTable(
                name: "MenuCategories");

            migrationBuilder.DropTable(
                name: "FunctionTypes");
        }
    }
}
