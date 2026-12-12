using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SurveyAndUntargetedTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Goals",
                table: "HealthProfile",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Parts",
                table: "HealthProfile",
                type: "INTEGER",
                nullable: false,
                // Profiles from before the survey keep every part of their plan (PlanParts.All).
                defaultValue: 7);

            migrationBuilder.AddColumn<int>(
                name: "WithoutTarget",
                table: "Goals",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WithoutTarget",
                table: "GoalHistory",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Goals",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "Parts",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "WithoutTarget",
                table: "Goals");

            migrationBuilder.DropColumn(
                name: "WithoutTarget",
                table: "GoalHistory");
        }
    }
}
