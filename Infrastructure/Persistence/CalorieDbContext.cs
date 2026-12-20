using Domain.Foods;
using Domain.Health;
using Domain.Tracking;
using Domain.Types;
using Infrastructure.Persistence.Conversion;
using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Microsoft.EntityFrameworkCore.Design")]
namespace Infrastructure.Persistence
{
    public class CalorieDbContext : DbContext
    {
        internal DbSet<ConsumableEntity> Consumables => this.Set<ConsumableEntity>();
        internal DbSet<NutritionEntity> Nutrition => this.Set<NutritionEntity>();
        internal DbSet<IngredientEntity> Ingredients => this.Set<IngredientEntity>();
        internal DbSet<SupplementEntity> Supplements => this.Set<SupplementEntity>();
        internal DbSet<PlannedExerciseEntity> PlannedExercises => this.Set<PlannedExerciseEntity>();
        internal DbSet<GoalsEntity> Goals => this.Set<GoalsEntity>();
        internal DbSet<GoalHistoryEntity> GoalHistory => this.Set<GoalHistoryEntity>();
        internal DbSet<HealthProfileEntity> HealthProfiles => this.Set<HealthProfileEntity>();
        internal DbSet<ExerciseDefinitionEntity> ExerciseLibrary => this.Set<ExerciseDefinitionEntity>();
        internal DbSet<DataSeedEntity> DataSeeds => this.Set<DataSeedEntity>();
        internal DbSet<CachedOnlineFoodEntity> OnlineFoodCache => this.Set<CachedOnlineFoodEntity>();
        internal DbSet<IntakeEntry> IntakeEntries => this.Set<IntakeEntry>();
        internal DbSet<ExcersizeEntry> ExcersizeEntries => this.Set<ExcersizeEntry>();
        internal DbSet<WeightEntry> WeightEntries => this.Set<WeightEntry>();
        internal DbSet<StepsEntry> StepsEntries => this.Set<StepsEntry>();
        internal DbSet<SupplementEntry> SupplementEntries => this.Set<SupplementEntry>();

        public CalorieDbContext(DbContextOptions<CalorieDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            ConfigureConsumables(modelBuilder);
            ConfigureNutrients(modelBuilder);
            ConfigureIngredients(modelBuilder);
            ConfigureSupplements(modelBuilder);
            ConfigurePlan(modelBuilder);
            ConfigureHealth(modelBuilder);
            ConfigureTimeSeries(modelBuilder);
            modelBuilder.Entity<CachedOnlineFoodEntity>(e =>
            {
                e.ToTable("OnlineFoodCache");
                e.HasKey(x => x.Key);
                e.Property(x => x.Key).HasMaxLength(120);
                e.Property(x => x.FoodKind)
                    .HasConversion<string>()
                    .HasMaxLength(20);
                e.Property(x => x.SearchText).IsRequired();
                e.Property(x => x.FoodJson).IsRequired();
                e.HasIndex(x => x.Barcode);
                e.HasIndex(x => x.LastSeen);
            });
            modelBuilder.Entity<DataSeedEntity>(e =>
            {
                e.ToTable("DataSeeds");
                e.HasKey(x => x.Name);
                e.Property(x => x.Name).HasMaxLength(100);
            });
        }

        private static void ConfigureConsumables(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ConsumableEntity>(e =>
            {
                e.ToTable("Consumables");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(200);
                e.Property(x => x.ImageUri)
                    .IsRequired()
                    .HasMaxLength(500);
                e.Property(x => x.ConsumableType)
                    .HasConversion<string>()
                    .IsRequired();
                e.Ignore(x => x.Serving);
                e.Property(x => x.FoodKind)
                    .HasConversion<string>()
                    .HasMaxLength(20);
                e.Property(x => x.SourceId).HasMaxLength(100);
                e.HasIndex(x => x.ConsumableType);
                e.HasIndex(x => x.Barcode);
                e.HasIndex(x => x.SourceId);
                e.HasIndex(x => x.IsCatalog);
            });
        }

        private static void ConfigureNutrients(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<NutritionEntity>(entity =>
            {
                entity.ToTable("Nutrition");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Calories).IsRequired();
                MapMicronutrients(entity.Property(x => x.Micronutrients));
                entity.HasOne<ConsumableEntity>()
                    .WithOne(c => c.Nutrition)
                    .HasForeignKey<NutritionEntity>(x => x.ConsumableId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(x => x.ConsumableId)
                    .IsUnique();
            });
        }

        private static void ConfigureIngredients(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<IngredientEntity>(entity =>
            {
                entity.ToTable("Ingredients");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Grams)
                    .IsRequired();
                entity.Property(x => x.Unit).HasMaxLength(100);
                entity.HasOne<ConsumableEntity>()
                    .WithMany(x => x.IngredientEntities)
                    .HasForeignKey(x => x.MealId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(x => x.Consumable)
                    .WithMany()
                    .HasForeignKey(x => x.ConsumableId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.MealId);
                entity.HasIndex(x => x.ConsumableId);
            });
        }

        private static void ConfigureSupplements(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SupplementEntity>(entity =>
            {
                entity.ToTable("Supplements");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
                entity.Property(x => x.DoseLabel).IsRequired().HasMaxLength(50);
                MapMicronutrients(entity.Property(x => x.PerDose));
            });
        }

        private static void ConfigurePlan(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PlannedExerciseEntity>(entity =>
            {
                entity.ToTable("PlannedExercises");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
            });

            modelBuilder.Entity<GoalsEntity>(entity =>
            {
                entity.ToTable("Goals");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Id).ValueGeneratedNever();
            });

            modelBuilder.Entity<GoalHistoryEntity>(entity =>
            {
                entity.ToTable("GoalHistory");
                entity.HasKey(x => x.Id);
                entity.HasIndex(x => x.EffectiveFrom).IsUnique();
            });
        }

        private static void ConfigureHealth(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<HealthProfileEntity>(entity =>
            {
                entity.ToTable("HealthProfile");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Id).ValueGeneratedNever();
                // Profiles from before check-ins get the default interval.
                entity.Property(x => x.CheckInWeeks).HasDefaultValue(2);
                entity.Property(x => x.CheckInReminder).HasDefaultValue(true);
                entity.Property(x => x.CheckInReminderTime).HasDefaultValue(HealthProfile.DefaultReminderTime);
            });

            modelBuilder.Entity<ExerciseDefinitionEntity>(entity =>
            {
                entity.ToTable("ExerciseLibrary");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.Id).ValueGeneratedNever();
                entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
                entity.Property(x => x.Category).HasConversion<string>().IsRequired();
                entity.HasIndex(x => x.Category);
                // Built-ins are seeded, so they exist as soon as the database is created.
                entity.HasData(BuiltInExercises.Create().Select((x, i) => ExerciseDefinitionEntity.From(x, i)));
            });
        }

        private static void ConfigureTimeSeries(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<IntakeEntry>(entity =>
            {
                ConfigureEntry(entity, "IntakeEntries");
                entity.Property(x => x.CaloriesConsumed)
                    .IsRequired();
                MapMicronutrients(entity.Property(x => x.Micronutrients));
            });

            modelBuilder.Entity<ExcersizeEntry>(entity =>
            {
                ConfigureEntry(entity, "ExcersizeEntries");
                entity.Property(x => x.CaloriesBurned)
                    .IsRequired();
                entity.HasIndex(x => x.PlannedExerciseId);
            });

            modelBuilder.Entity<WeightEntry>(entity =>
            {
                ConfigureEntry(entity, "WeightEntries");
                entity.Property(x => x.WeightKg)
                    .IsRequired();
            });

            modelBuilder.Entity<StepsEntry>(entity => ConfigureEntry(entity, "StepsEntries"));

            modelBuilder.Entity<SupplementEntry>(entity =>
            {
                ConfigureEntry(entity, "SupplementEntries");
                MapMicronutrients(entity.Property(x => x.Micronutrients));
            });
        }

        private static void ConfigureEntry<T>(EntityTypeBuilder<T> entity, string table) where T : TimeSeriesEntry
        {
            entity.ToTable(table);
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasIndex(x => x.Timestamp);
        }

        private static void MapMicronutrients(PropertyBuilder<MicronutrientAmounts> property) =>
            property
                .HasConversion(MicronutrientAmountsConversion.Converter, MicronutrientAmountsConversion.Comparer)
                .IsRequired();
    }
}
