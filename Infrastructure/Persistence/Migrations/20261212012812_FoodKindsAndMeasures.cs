using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FoodKindsAndMeasures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Position",
                table: "Ingredients",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "Quantity",
                table: "Ingredients",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "Ingredients",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DensityGramsPerMl",
                table: "Consumables",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FoodKind",
                table: "Consumables",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                // Foods saved before raw ingredients existed were scanned or typed from a label.
                defaultValue: "Packaged");

            migrationBuilder.AddColumn<decimal>(
                name: "PackageGrams",
                table: "Consumables",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PortionsJson",
                table: "Consumables",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceId",
                table: "Consumables",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Consumables_SourceId",
                table: "Consumables",
                column: "SourceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Consumables_SourceId",
                table: "Consumables");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "DensityGramsPerMl",
                table: "Consumables");

            migrationBuilder.DropColumn(
                name: "FoodKind",
                table: "Consumables");

            migrationBuilder.DropColumn(
                name: "PackageGrams",
                table: "Consumables");

            migrationBuilder.DropColumn(
                name: "PortionsJson",
                table: "Consumables");

            migrationBuilder.DropColumn(
                name: "SourceId",
                table: "Consumables");
        }
    }
}
