using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrainingGoalsAndFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ProgressionByFeedback",
                table: "PlannedExercises",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ProgressionLevel",
                table: "PlannedExercises",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CheckInWeeks",
                table: "HealthProfile",
                type: "INTEGER",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<int>(
                name: "FlexibilityAreas",
                table: "HealthProfile",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastCheckInOn",
                table: "HealthProfile",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProgressionMode",
                table: "HealthProfile",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsPosture",
                table: "ExerciseLibrary",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Stretches",
                table: "ExerciseLibrary",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Rating",
                table: "ExcersizeEntries",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000001"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000002"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000003"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000004"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000005"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000006"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000007"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000008"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000009"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000010"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000011"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000012"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000013"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000014"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { true, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000015"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000016"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { true, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000017"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000018"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000019"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000020"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000021"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { true, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000022"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000023"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000024"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000025"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000026"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000027"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000028"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000029"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000030"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000031"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000032"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000033"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000034"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000035"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000036"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000037"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { true, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000038"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { true, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000039"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { false, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000040"),
                columns: new[] { "IsPosture", "Stretches" },
                values: new object[] { true, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000101"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 50, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000102"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 51, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000103"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 52, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000104"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 53, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000105"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 54, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000106"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 55, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000107"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 57, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000108"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 58, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000109"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 59, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000110"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 60, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000111"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 61, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000112"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 62, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000113"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 63, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000114"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 56, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000201"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 64, 31 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000202"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { true, 65, 9 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000203"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 66, 31 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000204"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 67, 0 });

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000205"),
                columns: new[] { "IsPosture", "SortOrder", "Stretches" },
                values: new object[] { false, 68, 0 });

            migrationBuilder.InsertData(
                table: "ExerciseLibrary",
                columns: new[] { "Id", "Category", "DefaultMinutes", "DefaultReps", "DefaultSets", "Equipment", "IsBuiltIn", "IsFavourite", "IsIntervals", "IsPosture", "Met", "MuscleGroups", "Name", "SortOrder", "Stresses", "Stretches" },
                values: new object[,]
                {
                    { new Guid("e0000000-0000-0000-0000-000000000041"), "Strength", null, 12, 3, 0, true, false, false, true, 3.0m, 20, "Prone Y-T-W raise", 40, 0, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000042"), "Strength", null, 12, 3, 0, true, false, false, true, 2.8m, 20, "Wall angel", 41, 0, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000043"), "Strength", null, 15, 3, 1, true, false, false, true, 3.5m, 20, "Reverse fly", 42, 0, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000044"), "Strength", null, 10, 3, 0, true, false, false, false, 5.0m, 3, "Bulgarian split squat", 43, 1, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000045"), "Strength", null, 15, 3, 4, true, false, false, false, 3.5m, 2, "Cable glute kickback", 44, 0, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000046"), "Strength", null, 15, 3, 0, true, false, false, false, 2.8m, 2, "Clamshell", 45, 0, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000047"), "Strength", null, 12, 3, 0, true, false, false, false, 4.0m, 3, "Side lunge", 46, 1, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000048"), "Strength", null, 20, 3, 0, true, false, false, false, 3.8m, 64, "Bicycle crunch", 47, 2, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000049"), "Strength", null, 12, 3, 1, true, false, false, false, 3.5m, 32, "Hammer curl", 48, 0, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000050"), "Strength", null, 12, 3, 1, true, false, false, false, 4.0m, 48, "Arnold press", 49, 4, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000206"), "Mobility", 5, null, null, 0, true, false, false, false, 2.3m, 3, "Hip flexor stretch", 69, 0, 1 },
                    { new Guid("e0000000-0000-0000-0000-000000000207"), "Mobility", 5, null, null, 0, true, false, false, false, 2.3m, 2, "Pigeon stretch", 70, 1, 1 },
                    { new Guid("e0000000-0000-0000-0000-000000000208"), "Mobility", 5, null, null, 0, true, false, false, false, 2.3m, 1, "Hamstring stretch", 71, 0, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000209"), "Mobility", 5, null, null, 0, true, false, false, false, 2.5m, 3, "Deep squat hold", 72, 1, 17 },
                    { new Guid("e0000000-0000-0000-0000-000000000210"), "Mobility", 5, null, null, 0, true, false, false, true, 2.3m, 68, "Cat-cow", 73, 0, 8 },
                    { new Guid("e0000000-0000-0000-0000-000000000211"), "Mobility", 5, null, null, 0, true, false, false, true, 2.3m, 4, "Thoracic rotation", 74, 0, 12 },
                    { new Guid("e0000000-0000-0000-0000-000000000212"), "Mobility", 5, null, null, 0, true, false, false, true, 2.3m, 24, "Doorway chest stretch", 75, 0, 4 },
                    { new Guid("e0000000-0000-0000-0000-000000000213"), "Mobility", 5, null, null, 0, true, false, false, false, 2.5m, 16, "Shoulder pass-through", 76, 4, 4 },
                    { new Guid("e0000000-0000-0000-0000-000000000214"), "Mobility", 5, null, null, 0, true, false, false, false, 2.3m, 1, "Calf stretch", 77, 0, 16 },
                    { new Guid("e0000000-0000-0000-0000-000000000215"), "Mobility", 5, null, null, 0, true, false, false, false, 2.5m, 1, "Ankle mobility drill", 78, 0, 16 },
                    { new Guid("e0000000-0000-0000-0000-000000000216"), "Mobility", 5, null, null, 0, true, false, false, false, 2.0m, 4, "Child's pose", 79, 1, 9 },
                    { new Guid("e0000000-0000-0000-0000-000000000217"), "Mobility", 5, null, null, 0, true, false, false, false, 2.8m, 128, "World's greatest stretch", 80, 0, 11 },
                    { new Guid("e0000000-0000-0000-0000-000000000218"), "Mobility", 5, null, null, 0, true, false, false, false, 2.0m, 5, "Seated forward fold", 81, 2, 10 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000041"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000042"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000043"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000044"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000045"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000046"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000047"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000048"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000049"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000050"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000206"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000207"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000208"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000209"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000210"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000211"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000212"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000213"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000214"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000215"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000216"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000217"));

            migrationBuilder.DeleteData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000218"));

            migrationBuilder.DropColumn(
                name: "ProgressionByFeedback",
                table: "PlannedExercises");

            migrationBuilder.DropColumn(
                name: "ProgressionLevel",
                table: "PlannedExercises");

            migrationBuilder.DropColumn(
                name: "CheckInWeeks",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "FlexibilityAreas",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "LastCheckInOn",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "ProgressionMode",
                table: "HealthProfile");

            migrationBuilder.DropColumn(
                name: "IsPosture",
                table: "ExerciseLibrary");

            migrationBuilder.DropColumn(
                name: "Stretches",
                table: "ExerciseLibrary");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "ExcersizeEntries");

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000101"),
                column: "SortOrder",
                value: 40);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000102"),
                column: "SortOrder",
                value: 41);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000103"),
                column: "SortOrder",
                value: 42);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000104"),
                column: "SortOrder",
                value: 43);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000105"),
                column: "SortOrder",
                value: 44);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000106"),
                column: "SortOrder",
                value: 45);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000107"),
                column: "SortOrder",
                value: 47);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000108"),
                column: "SortOrder",
                value: 48);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000109"),
                column: "SortOrder",
                value: 49);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000110"),
                column: "SortOrder",
                value: 50);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000111"),
                column: "SortOrder",
                value: 51);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000112"),
                column: "SortOrder",
                value: 52);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000113"),
                column: "SortOrder",
                value: 53);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000114"),
                column: "SortOrder",
                value: 46);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000201"),
                column: "SortOrder",
                value: 54);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000202"),
                column: "SortOrder",
                value: 55);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000203"),
                column: "SortOrder",
                value: 56);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000204"),
                column: "SortOrder",
                value: 57);

            migrationBuilder.UpdateData(
                table: "ExerciseLibrary",
                keyColumn: "Id",
                keyValue: new Guid("e0000000-0000-0000-0000-000000000205"),
                column: "SortOrder",
                value: 58);
        }
    }
}
