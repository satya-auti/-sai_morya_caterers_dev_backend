using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaiMoryaCaterers.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MultipleRecipesAndSoftDisable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Recipes_FoodItemId",
                table: "Recipes");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Recipes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "Recipes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RecipeName",
                table: "Recipes",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_FoodItemId",
                table: "Recipes",
                column: "FoodItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Recipes_FoodItemId",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "RecipeName",
                table: "Recipes");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_FoodItemId",
                table: "Recipes",
                column: "FoodItemId",
                unique: true);
        }
    }
}
