using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ManualEnergyAndPace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MaintenanceKcal",
                table: "HealthProfile",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MeasuredBmrKcal",
                table: "HealthProfile",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WeeklyChangeKg",
                table: "HealthProfile",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaintenanceKcal",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "MeasuredBmrKcal",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "WeeklyChangeKg",
                table: "HealthProfile");
        }
    }
}
