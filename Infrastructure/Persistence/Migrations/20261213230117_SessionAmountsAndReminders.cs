using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SessionAmountsAndReminders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CheckInReminder",
                table: "HealthProfile",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "CheckInReminderTime",
                table: "HealthProfile",
                type: "TEXT",
                nullable: false,
                defaultValue: new TimeSpan(0, 9, 0, 0, 0));

            migrationBuilder.AddColumn<int>(
                name: "Reps",
                table: "ExcersizeEntries",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Sets",
                table: "ExcersizeEntries",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "ExcersizeEntries",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CheckInReminder",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "CheckInReminderTime",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "Reps",
                table: "ExcersizeEntries");

            migrationBuilder.DropColumn(
                name: "Sets",
                table: "ExcersizeEntries");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "ExcersizeEntries");
        }
    }
}
