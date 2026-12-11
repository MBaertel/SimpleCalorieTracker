using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Consumables",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    ImageUri = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    ConsumableType = table.Column<string>(type: "TEXT", nullable: false),
                    Barcode = table.Column<string>(type: "TEXT", nullable: true),
                    ServingLabel = table.Column<string>(type: "TEXT", nullable: true),
                    ServingGrams = table.Column<decimal>(type: "TEXT", nullable: true),
                    CookedWeightGrams = table.Column<decimal>(type: "TEXT", nullable: true),
                    Portions = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Consumables", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExcersizeEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    CaloriesBurned = table.Column<decimal>(type: "TEXT", nullable: false),
                    DurationMinutes = table.Column<int>(type: "INTEGER", nullable: true),
                    PlannedExerciseId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExcersizeEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExerciseLibrary",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    MuscleGroups = table.Column<int>(type: "INTEGER", nullable: false),
                    Met = table.Column<decimal>(type: "TEXT", nullable: false),
                    IsFavourite = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsBuiltIn = table.Column<bool>(type: "INTEGER", nullable: false),
                    Equipment = table.Column<int>(type: "INTEGER", nullable: false),
                    Stresses = table.Column<int>(type: "INTEGER", nullable: false),
                    IsIntervals = table.Column<bool>(type: "INTEGER", nullable: false),
                    DefaultSets = table.Column<int>(type: "INTEGER", nullable: true),
                    DefaultReps = table.Column<int>(type: "INTEGER", nullable: true),
                    DefaultMinutes = table.Column<int>(type: "INTEGER", nullable: true),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseLibrary", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GoalHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EffectiveFrom = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CaloriesPerDay = table.Column<decimal>(type: "TEXT", nullable: false),
                    ProteinGrams = table.Column<decimal>(type: "TEXT", nullable: false),
                    CarbsGrams = table.Column<decimal>(type: "TEXT", nullable: false),
                    FatGrams = table.Column<decimal>(type: "TEXT", nullable: false),
                    StepsPerDay = table.Column<int>(type: "INTEGER", nullable: false),
                    ActiveMinutesPerDay = table.Column<int>(type: "INTEGER", nullable: false),
                    ActiveMinutesPerWeek = table.Column<int>(type: "INTEGER", nullable: false),
                    LockedTargets = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoalHistory", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Goals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    CaloriesPerDay = table.Column<decimal>(type: "TEXT", nullable: false),
                    ProteinGrams = table.Column<decimal>(type: "TEXT", nullable: false),
                    CarbsGrams = table.Column<decimal>(type: "TEXT", nullable: false),
                    FatGrams = table.Column<decimal>(type: "TEXT", nullable: false),
                    StepsPerDay = table.Column<int>(type: "INTEGER", nullable: false),
                    ActiveMinutesPerDay = table.Column<int>(type: "INTEGER", nullable: false),
                    ActiveMinutesPerWeek = table.Column<int>(type: "INTEGER", nullable: false),
                    LockedTargets = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Goals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HealthProfile",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    Sex = table.Column<int>(type: "INTEGER", nullable: true),
                    BirthDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    HeightCm = table.Column<decimal>(type: "TEXT", nullable: true),
                    ActivityLevel = table.Column<int>(type: "INTEGER", nullable: true),
                    BodyFatPercent = table.Column<decimal>(type: "TEXT", nullable: true),
                    TargetWeightKg = table.Column<decimal>(type: "TEXT", nullable: true),
                    TargetBodyFatPercent = table.Column<decimal>(type: "TEXT", nullable: true),
                    Rate = table.Column<int>(type: "INTEGER", nullable: false),
                    TrainingGoals = table.Column<int>(type: "INTEGER", nullable: false),
                    FocusAreas = table.Column<int>(type: "INTEGER", nullable: false),
                    SessionsPerWeek = table.Column<int>(type: "INTEGER", nullable: false),
                    MinutesPerSession = table.Column<int>(type: "INTEGER", nullable: false),
                    PreferredDaysMask = table.Column<int>(type: "INTEGER", nullable: false),
                    Experience = table.Column<int>(type: "INTEGER", nullable: false),
                    Equipment = table.Column<int>(type: "INTEGER", nullable: false),
                    Limitations = table.Column<int>(type: "INTEGER", nullable: false),
                    ExcludedExerciseIds = table.Column<string>(type: "TEXT", nullable: false),
                    Style = table.Column<int>(type: "INTEGER", nullable: false),
                    IncludeWarmUp = table.Column<bool>(type: "INTEGER", nullable: false),
                    IncludeCoolDown = table.Column<bool>(type: "INTEGER", nullable: false),
                    Progression = table.Column<int>(type: "INTEGER", nullable: false),
                    PlanStartedOn = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CalorieAdjustment = table.Column<decimal>(type: "TEXT", nullable: false),
                    LastAdjustedOn = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HealthProfile", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IntakeEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ConsumableId = table.Column<Guid>(type: "TEXT", nullable: true),
                    AmountGrams = table.Column<decimal>(type: "TEXT", nullable: true),
                    CaloriesConsumed = table.Column<decimal>(type: "TEXT", nullable: false),
                    Protein = table.Column<decimal>(type: "TEXT", nullable: true),
                    Carbs = table.Column<decimal>(type: "TEXT", nullable: true),
                    Fat = table.Column<decimal>(type: "TEXT", nullable: true),
                    Sugar = table.Column<decimal>(type: "TEXT", nullable: true),
                    Salt = table.Column<decimal>(type: "TEXT", nullable: true),
                    Fiber = table.Column<decimal>(type: "TEXT", nullable: true),
                    Micronutrients = table.Column<string>(type: "TEXT", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntakeEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlannedExercises",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    DaysMask = table.Column<int>(type: "INTEGER", nullable: false),
                    DurationMinutes = table.Column<int>(type: "INTEGER", nullable: true),
                    EstimatedCalories = table.Column<decimal>(type: "TEXT", nullable: true),
                    Sets = table.Column<int>(type: "INTEGER", nullable: true),
                    Reps = table.Column<int>(type: "INTEGER", nullable: true),
                    WeightKg = table.Column<decimal>(type: "TEXT", nullable: true),
                    ExerciseId = table.Column<Guid>(type: "TEXT", nullable: true),
                    IsGenerated = table.Column<bool>(type: "INTEGER", nullable: false),
                    ProgressionStartsOn = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ProgressionRepsPerWeek = table.Column<decimal>(type: "TEXT", nullable: false),
                    ProgressionDurationPercentPerWeek = table.Column<decimal>(type: "TEXT", nullable: false),
                    ProgressionMaxReps = table.Column<int>(type: "INTEGER", nullable: true),
                    ProgressionMaxSets = table.Column<int>(type: "INTEGER", nullable: true),
                    ProgressionMaxMinutes = table.Column<int>(type: "INTEGER", nullable: true),
                    ProgressionWeightPercentPerStep = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlannedExercises", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StepsEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Steps = table.Column<int>(type: "INTEGER", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StepsEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupplementEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SupplementId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Doses = table.Column<decimal>(type: "TEXT", nullable: false),
                    Micronutrients = table.Column<string>(type: "TEXT", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplementEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Supplements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    DoseLabel = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    PerDose = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Supplements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeightEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    WeightKg = table.Column<decimal>(type: "TEXT", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeightEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ingredients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MealId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ConsumableId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Grams = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ingredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ingredients_Consumables_ConsumableId",
                        column: x => x.ConsumableId,
                        principalTable: "Consumables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ingredients_Consumables_MealId",
                        column: x => x.MealId,
                        principalTable: "Consumables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Nutrition",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ConsumableId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Calories = table.Column<decimal>(type: "TEXT", nullable: false),
                    Protein = table.Column<decimal>(type: "TEXT", nullable: false),
                    Carbs = table.Column<decimal>(type: "TEXT", nullable: false),
                    Fat = table.Column<decimal>(type: "TEXT", nullable: false),
                    Sugar = table.Column<decimal>(type: "TEXT", nullable: false),
                    Salt = table.Column<decimal>(type: "TEXT", nullable: false),
                    Fiber = table.Column<decimal>(type: "TEXT", nullable: false),
                    Micronutrients = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Nutrition", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Nutrition_Consumables_ConsumableId",
                        column: x => x.ConsumableId,
                        principalTable: "Consumables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ExerciseLibrary",
                columns: new[] { "Id", "Category", "DefaultMinutes", "DefaultReps", "DefaultSets", "Equipment", "IsBuiltIn", "IsFavourite", "IsIntervals", "Met", "MuscleGroups", "Name", "SortOrder", "Stresses" },
                values: new object[,]
                {
                    { new Guid("e0000000-0000-0000-0000-000000000001"), "Strength", null, 10, 3, 2, true, false, false, 5.0m, 67, "Squat", 0, 3 },
                    { new Guid("e0000000-0000-0000-0000-000000000002"), "Strength", null, 10, 3, 2, true, false, false, 6.0m, 7, "Deadlift", 1, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000003"), "Strength", null, 10, 3, 2, true, false, false, 5.0m, 56, "Bench press", 2, 12 },
                    { new Guid("e0000000-0000-0000-0000-000000000004"), "Strength", null, 10, 3, 2, true, false, false, 5.0m, 36, "Barbell row", 3, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000005"), "Strength", null, 10, 3, 2, true, false, false, 5.0m, 48, "Overhead press", 4, 6 },
                    { new Guid("e0000000-0000-0000-0000-000000000006"), "Strength", null, 8, 3, 16, true, false, false, 8.0m, 36, "Pull-up", 5, 4 },
                    { new Guid("e0000000-0000-0000-0000-000000000007"), "Strength", null, 12, 3, 0, true, false, false, 3.8m, 104, "Push-up", 6, 8 },
                    { new Guid("e0000000-0000-0000-0000-000000000008"), "Strength", null, 10, 3, 0, true, false, false, 4.0m, 3, "Lunge", 7, 1 },
                    { new Guid("e0000000-0000-0000-0000-000000000009"), "Strength", null, 10, 3, 2, true, false, false, 5.0m, 7, "Romanian deadlift", 8, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000010"), "Strength", null, 10, 3, 2, true, false, false, 4.0m, 3, "Hip thrust", 9, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000011"), "Strength", null, 10, 3, 4, true, false, false, 5.0m, 3, "Leg press", 10, 1 },
                    { new Guid("e0000000-0000-0000-0000-000000000012"), "Strength", null, 10, 3, 4, true, false, false, 4.0m, 36, "Lat pulldown", 11, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000013"), "Strength", null, 10, 3, 1, true, false, false, 5.0m, 24, "Incline dumbbell press", 12, 4 },
                    { new Guid("e0000000-0000-0000-0000-000000000014"), "Strength", null, 10, 3, 4, true, false, false, 4.0m, 4, "Seated cable row", 13, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000015"), "Strength", null, 15, 3, 1, true, false, false, 3.5m, 16, "Lateral raise", 14, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000016"), "Strength", null, 15, 3, 4, true, false, false, 3.5m, 20, "Face pull", 15, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000017"), "Strength", null, 10, 3, 1, true, false, false, 3.5m, 32, "Biceps curl", 16, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000018"), "Strength", null, 10, 3, 0, true, false, false, 3.8m, 40, "Triceps dip", 17, 12 },
                    { new Guid("e0000000-0000-0000-0000-000000000019"), "Strength", null, 15, 3, 0, true, false, false, 3.5m, 1, "Calf raise", 18, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000020"), "Strength", null, 15, 3, 0, true, false, false, 3.5m, 66, "Glute bridge", 19, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000021"), "Strength", 5, null, 3, 0, true, false, false, 3.8m, 64, "Plank", 20, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000022"), "Strength", null, 10, 3, 16, true, false, false, 4.0m, 64, "Hanging leg raise", 21, 4 },
                    { new Guid("e0000000-0000-0000-0000-000000000023"), "Strength", null, 20, 3, 0, true, false, false, 3.8m, 64, "Russian twist", 22, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000024"), "Strength", null, 15, 3, 8, true, false, false, 8.0m, 195, "Kettlebell swing", 23, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000025"), "Strength", null, 10, 3, 1, true, false, false, 5.0m, 67, "Goblet squat", 24, 1 },
                    { new Guid("e0000000-0000-0000-0000-000000000026"), "Strength", null, 15, 3, 0, true, false, false, 3.5m, 3, "Bodyweight squat", 25, 1 },
                    { new Guid("e0000000-0000-0000-0000-000000000027"), "Strength", null, 10, 3, 1, true, false, false, 5.0m, 56, "Dumbbell bench press", 26, 4 },
                    { new Guid("e0000000-0000-0000-0000-000000000028"), "Strength", null, 10, 3, 1, true, false, false, 4.5m, 36, "Dumbbell row", 27, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000029"), "Strength", null, 10, 3, 1, true, false, false, 4.5m, 48, "Dumbbell shoulder press", 28, 4 },
                    { new Guid("e0000000-0000-0000-0000-000000000030"), "Strength", null, 10, 3, 0, true, false, false, 4.0m, 3, "Step-up", 29, 1 },
                    { new Guid("e0000000-0000-0000-0000-000000000031"), "Strength", null, 10, 3, 1, true, false, false, 4.5m, 7, "Dumbbell Romanian deadlift", 30, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000032"), "Strength", null, 10, 3, 16, true, false, false, 4.0m, 36, "Inverted row", 31, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000033"), "Strength", null, 10, 3, 4, true, false, false, 4.0m, 1, "Leg curl", 32, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000034"), "Strength", null, 12, 3, 4, true, false, false, 3.5m, 8, "Cable chest fly", 33, 4 },
                    { new Guid("e0000000-0000-0000-0000-000000000035"), "Strength", null, 10, 3, 1, true, false, false, 3.5m, 32, "Triceps extension", 34, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000036"), "Strength", null, 10, 3, 0, true, false, false, 4.0m, 48, "Pike push-up", 35, 12 },
                    { new Guid("e0000000-0000-0000-0000-000000000037"), "Strength", null, 12, 3, 0, true, false, false, 3.0m, 64, "Dead bug", 36, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000038"), "Strength", null, 12, 3, 0, true, false, false, 3.0m, 68, "Bird dog", 37, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000039"), "Strength", 4, null, 3, 0, true, false, false, 3.5m, 64, "Side plank", 38, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000040"), "Strength", null, 12, 3, 0, true, false, false, 3.0m, 6, "Superman", 39, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000101"), "Cardio", 30, null, null, 0, true, false, false, 9.8m, 1, "Running", 40, 17 },
                    { new Guid("e0000000-0000-0000-0000-000000000102"), "Cardio", 30, null, null, 32, true, false, false, 7.5m, 1, "Cycling", 41, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000103"), "Cardio", 30, null, null, 32, true, false, false, 7.0m, 133, "Rowing machine", 42, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000104"), "Cardio", 30, null, null, 64, true, false, false, 7.0m, 128, "Swimming", 43, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000105"), "Cardio", 30, null, null, 0, true, false, false, 4.3m, 1, "Brisk walking", 44, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000106"), "Cardio", 30, null, null, 32, true, false, false, 5.0m, 129, "Elliptical trainer", 45, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000107"), "Cardio", 30, null, null, 0, true, false, false, 8.8m, 3, "Stair climbing", 47, 1 },
                    { new Guid("e0000000-0000-0000-0000-000000000108"), "Cardio", 15, null, null, 0, true, false, true, 11.0m, 129, "Jump rope", 48, 17 },
                    { new Guid("e0000000-0000-0000-0000-000000000109"), "Cardio", 20, null, null, 0, true, false, true, 8.0m, 128, "HIIT", 49, 17 },
                    { new Guid("e0000000-0000-0000-0000-000000000110"), "Cardio", 15, null, null, 0, true, false, true, 8.0m, 128, "Burpees", 50, 25 },
                    { new Guid("e0000000-0000-0000-0000-000000000111"), "Cardio", 25, null, null, 32, true, false, true, 8.5m, 1, "Bike intervals", 51, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000112"), "Cardio", 20, null, null, 32, true, false, true, 8.5m, 132, "Rowing intervals", 52, 2 },
                    { new Guid("e0000000-0000-0000-0000-000000000113"), "Cardio", 25, null, null, 0, true, false, true, 6.0m, 128, "Low-impact circuit", 53, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000114"), "Cardio", 30, null, null, 32, true, false, false, 6.0m, 3, "Incline walking", 46, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000201"), "Mobility", 30, null, null, 0, true, false, false, 2.5m, 192, "Yoga", 54, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000202"), "Mobility", 30, null, null, 0, true, false, false, 3.0m, 64, "Pilates", 55, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000203"), "Mobility", 15, null, null, 0, true, false, false, 2.3m, 128, "Stretching", 56, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000204"), "Mobility", 5, null, null, 0, true, false, false, 3.5m, 128, "Warm-up", 57, 0 },
                    { new Guid("e0000000-0000-0000-0000-000000000205"), "Mobility", 5, null, null, 0, true, false, false, 2.3m, 128, "Cool-down stretch", 58, 0 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Consumables_Barcode",
                table: "Consumables",
                column: "Barcode");

            migrationBuilder.CreateIndex(
                name: "IX_Consumables_ConsumableType",
                table: "Consumables",
                column: "ConsumableType");

            migrationBuilder.CreateIndex(
                name: "IX_ExcersizeEntries_PlannedExerciseId",
                table: "ExcersizeEntries",
                column: "PlannedExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_ExcersizeEntries_Timestamp",
                table: "ExcersizeEntries",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseLibrary_Category",
                table: "ExerciseLibrary",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_GoalHistory_EffectiveFrom",
                table: "GoalHistory",
                column: "EffectiveFrom",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_ConsumableId",
                table: "Ingredients",
                column: "ConsumableId");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_MealId",
                table: "Ingredients",
                column: "MealId");

            migrationBuilder.CreateIndex(
                name: "IX_IntakeEntries_Timestamp",
                table: "IntakeEntries",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_Nutrition_ConsumableId",
                table: "Nutrition",
                column: "ConsumableId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StepsEntries_Timestamp",
                table: "StepsEntries",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_SupplementEntries_Timestamp",
                table: "SupplementEntries",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_WeightEntries_Timestamp",
                table: "WeightEntries",
                column: "Timestamp");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExcersizeEntries");

            migrationBuilder.DropTable(
                name: "ExerciseLibrary");

            migrationBuilder.DropTable(
                name: "GoalHistory");

            migrationBuilder.DropTable(
                name: "Goals");

            migrationBuilder.DropTable(
                name: "HealthProfile");

            migrationBuilder.DropTable(
                name: "Ingredients");

            migrationBuilder.DropTable(
                name: "IntakeEntries");

            migrationBuilder.DropTable(
                name: "Nutrition");

            migrationBuilder.DropTable(
                name: "PlannedExercises");

            migrationBuilder.DropTable(
                name: "StepsEntries");

            migrationBuilder.DropTable(
                name: "SupplementEntries");

            migrationBuilder.DropTable(
                name: "Supplements");

            migrationBuilder.DropTable(
                name: "WeightEntries");

            migrationBuilder.DropTable(
                name: "Consumables");
        }
    }
}
