using Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

[assembly: InternalsVisibleTo("Microsoft.EntityFrameworkCore.Design")]
namespace Infrastructure.Persistence
{

    public class CalorieDbContext : DbContext
    {
        internal DbSet<ConsumableEntity> Consumables => this.Set<ConsumableEntity>();
        internal DbSet<NutritionEntity> Nutrition => this.Set<NutritionEntity>();
        internal DbSet<IngredientEntity> Ingredients => this.Set<IngredientEntity>();

        public CalorieDbContext(DbContextOptions<CalorieDbContext> options)
            :base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureConsumables(modelBuilder);
            ConfigureNutrients(modelBuilder);
            ConfigureIngredients(modelBuilder);


        }

        private void ConfigureConsumables(ModelBuilder modelBuilder)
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

                e.HasIndex(x => x.ConsumableType);
            });
        }

        private void ConfigureNutrients(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<NutritionEntity>(entity =>
            {
                entity.ToTable("Nutrition");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Calories).IsRequired();

                entity.HasOne<ConsumableEntity>()
                    .WithOne(c => c.Nutrition)
                    .HasForeignKey<NutritionEntity>(x => x.ConsumableId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(x => x.ConsumableId)
                    .IsUnique();
            });
        } 

        private void ConfigureIngredients(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<IngredientEntity>(entity =>
            {
                entity.ToTable("Ingredients");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Grams)
                    .IsRequired();

                entity.HasOne<ConsumableEntity>()
                    .WithMany()
                    .HasForeignKey(x => x.MealId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne<ConsumableEntity>()
                    .WithMany()
                    .HasForeignKey(x => x.ConsumableId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(x => x.MealId);
                entity.HasIndex(x => x.ConsumableId);
            });
        }

    }
}
