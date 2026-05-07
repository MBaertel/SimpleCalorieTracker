using CalorieTracker.Domain.Tracking;
using CalorieTracker.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Microsoft.EntityFrameworkCore.Design")]
[assembly: InternalsVisibleTo("CalorieTracker.Unit.Tests")]
[assembly: InternalsVisibleTo("CalorieTracker.Integration.Tests")]

namespace CalorieTracker.Infrastructure.Persistence;

public class CalorieDbContext(DbContextOptions<CalorieDbContext> options) : DbContext(options)
{
    internal DbSet<ConsumableEntity> Consumables    => Set<ConsumableEntity>();
    internal DbSet<NutritionEntity>  Nutrition      => Set<NutritionEntity>();
    internal DbSet<IngredientEntity> Ingredients    => Set<IngredientEntity>();
    internal DbSet<ScheduleEntity>   Schedules      => Set<ScheduleEntity>();
    internal DbSet<ScheduleEntry>    ScheduleEntries => Set<ScheduleEntry>();
    internal DbSet<IntakeEntry>      IntakeEntries   => Set<IntakeEntry>();
    internal DbSet<ExerciseEntry>    ExerciseEntries => Set<ExerciseEntry>();
    internal DbSet<WeightEntry>        WeightEntries => Set<WeightEntry>();
    internal DbSet<ResolvedFoodEntity> ResolvedFoods => Set<ResolvedFoodEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigureConsumables(modelBuilder);
        ConfigureNutrition(modelBuilder);
        ConfigureIngredients(modelBuilder);
        ConfigureSchedules(modelBuilder);
        ConfigureTimeSeries(modelBuilder);
        ConfigureResolvedFoods(modelBuilder);
    }

    private static void ConfigureConsumables(ModelBuilder mb)
    {
        mb.Entity<ConsumableEntity>(e =>
        {
            e.ToTable("Consumables");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.ImageUri).IsRequired().HasMaxLength(500);
            e.Property(x => x.ConsumableType).HasConversion<string>().IsRequired();
            e.HasIndex(x => x.ConsumableType);
            e.HasIndex(x => x.Barcode);
        });
    }

    private static void ConfigureNutrition(ModelBuilder mb)
    {
        mb.Entity<NutritionEntity>(e =>
        {
            e.ToTable("Nutrition");
            e.HasKey(x => x.Id);
            e.Property(x => x.Calories).IsRequired();
            e.HasOne<ConsumableEntity>()
                .WithOne(c => c.Nutrition)
                .HasForeignKey<NutritionEntity>(x => x.ConsumableId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.ConsumableId).IsUnique();
        });
    }

    private static void ConfigureIngredients(ModelBuilder mb)
    {
        mb.Entity<IngredientEntity>(e =>
        {
            e.ToTable("Ingredients");
            e.HasKey(x => x.Id);
            e.Property(x => x.Grams).IsRequired();
            e.HasOne<ConsumableEntity>()
                .WithMany()
                .HasForeignKey(x => x.MealId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Consumable)
                .WithMany()
                .HasForeignKey(x => x.ConsumableId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.MealId);
            e.HasIndex(x => x.ConsumableId);
        });
    }

    private static void ConfigureSchedules(ModelBuilder mb)
    {
        mb.Entity<ScheduleEntry>(e =>
        {
            e.ToTable("ScheduleEntries");
            e.HasKey(x => new { x.ScheduleId, x.Day });
            e.Property(x => x.Target).IsRequired();
        });

        mb.Entity<ScheduleEntity>(e =>
        {
            e.ToTable("Schedules");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired();
            e.Property(x => x.SaveOrder).IsRequired();
            e.HasMany(x => x.Targets)
                .WithOne()
                .HasForeignKey(x => x.ScheduleId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureTimeSeries(ModelBuilder mb)
    {
        mb.Entity<IntakeEntry>(e =>
        {
            e.ToTable("IntakeEntries");
            e.HasKey(x => x.Timestamp);
            e.HasIndex(x => x.Timestamp);
        });

        mb.Entity<ExerciseEntry>(e =>
        {
            e.ToTable("ExerciseEntries");
            e.HasKey(x => x.Timestamp);
            e.Property(x => x.CaloriesBurned).IsRequired();
            e.HasIndex(x => x.Timestamp);
        });

        mb.Entity<WeightEntry>(e =>
        {
            e.ToTable("WeightEntries");
            e.HasKey(x => x.Timestamp);
            e.Property(x => x.WeightKg).IsRequired();
            e.HasIndex(x => x.Timestamp);
        });
    }

    private static void ConfigureResolvedFoods(ModelBuilder mb)
    {
        mb.Entity<ResolvedFoodEntity>(e =>
        {
            e.ToTable("ResolvedFoods");
            e.HasKey(x => x.Id);
            e.Property(x => x.QueryKey).IsRequired().HasMaxLength(500);
            e.Property(x => x.ResultJson).IsRequired();
            e.HasIndex(x => x.QueryKey);
            e.HasIndex(x => x.ExpiresAt);
        });
    }
}
