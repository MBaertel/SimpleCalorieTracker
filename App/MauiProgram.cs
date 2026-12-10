using App.Handlers;
using App.Navigation;
using App.Resources.Themes;
using App.Services;
using App.Theming;
using App.ViewModels;
using App.Views;
using ApplicationLibrary.ExercisePlan;
using ApplicationLibrary.Foods;
using ApplicationLibrary.Goals;
using ApplicationLibrary.HealthPlan;
using ApplicationLibrary.HealthPlan.Agent;
using ApplicationLibrary.Persistence.Health;
using ApplicationLibrary.Persistence.Consumables;
using ApplicationLibrary.Persistence.Exercise;
using ApplicationLibrary.Persistence.Goals;
using ApplicationLibrary.Persistence.Scheduling;
using ApplicationLibrary.Persistence.Supplements;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationLibrary.TrackingService;
using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Services;
using Infrastructure.Persistence;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;
using Infrastructure.Services.WebServices.OpenFoodFacts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace App
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("Inter-Regular.ttf", "InterRegular");
                    fonts.AddFont("Inter-Medium.ttf", "InterMedium");
                    fonts.AddFont("Inter-SemiBold.ttf", "InterSemiBold");
                    fonts.AddFont("Inter-Bold.ttf", "InterBold");
                    fonts.AddFont("SpaceGrotesk-Medium.ttf", "GroteskMedium");
                    fonts.AddFont("SpaceGrotesk-Bold.ttf", "GroteskBold");
                });

            BorderlessEntry.Register();

            AddBackend(builder.Services);
            AddUi(builder.Services);

#if DEBUG
            builder.Logging.AddDebug();
#endif

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var context = app.Services.GetRequiredService<CalorieDbContext>();
                context.Database.EnsureCreated();
                // The first day of use gets the default targets; earlier days have none (N/A).
                scope.ServiceProvider.GetRequiredService<IGoalService>().EnsureStartedAsync().GetAwaiter().GetResult();
            }

            // Recalculate the health plan whenever the weight log changes.
            app.Services.GetRequiredService<HealthPlanCoordinator>().Start();

            return app;
        }

        private static void AddBackend(IServiceCollection services)
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            services.AddDbContext<CalorieDbContext>(options =>
            {
                options.UseSqlite(connection);
            });

            services.AddHttpClient<IOnlineFoodDatabase, StagingOFFClient>();

            // Write side
            services.AddScoped<IConsumableRepository, EFConsumableRepository>();
            services.AddScoped<IScheduleRepository, EFScheduleRepository>();
            services.AddScoped<ITrackingRepository, EFTrackingRepository>();
            services.AddScoped<IGoalRepository, EFGoalRepository>();
            services.AddScoped<IExercisePlanRepository, EFExercisePlanRepository>();
            services.AddScoped<ISupplementRepository, EFSupplementRepository>();
            services.AddScoped<IHealthProfileRepository, EFHealthProfileRepository>();
            services.AddScoped<IExerciseLibraryRepository, EFExerciseLibraryRepository>();
            // Read side
            services.AddScoped<IConsumableQueries, EFConsumableQueries>();
            services.AddScoped<IScheduleQueries, EFScheduleQueries>();
            services.AddScoped<ITrackingQueries, EFTrackingQueries>();
            services.AddScoped<IExercisePlanQueries, EFExercisePlanQueries>();
            services.AddScoped<ISupplementQueries, EFSupplementQueries>();
            services.AddScoped<IExerciseLibraryQueries, EFExerciseLibraryQueries>();

            services.AddScoped<IEventBus, AsyncEventBus>();
            services.AddScoped<IGoalService, GoalService>();
            services.AddScoped<IDailySummaryService, DailySummaryService>();
            services.AddScoped<ITrackingService, DefaultTrackingService>();
            services.AddScoped<IExercisePlanService, ExercisePlanService>();
            services.AddScoped<IFoodLookupService, FoodLookupService>();
            services.AddScoped<IExerciseLibraryService, ExerciseLibraryService>();
            services.AddScoped<IHealthPlanService, HealthPlanService>();
            services.AddSingleton<HealthPlanCoordinator>();
            // The operations a future in-app assistant will call as tools.
            services.AddScoped<HealthPlanTools>();
        }

        private static void AddUi(IServiceCollection services)
        {
            // Themes: the first registered one is the default.
            services.AddSingleton(new ThemeDefinition("fresh", "Fresh", () => new DefaultLightTheme(), () => new DefaultDarkTheme()));
            services.AddSingleton(new ThemeDefinition("plum", "Plum", () => new PlumTheme()));
            services.AddSingleton(Preferences.Default);
            services.AddSingleton<IThemeService, ThemeService>();

            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<IBarcodeScanner, ManualBarcodeEntry>();
            services.AddSingleton<MealDraft>();
            services.AddSingleton<FoodActions>();

            // One window, so the frame, tabs and sheet live for the app's lifetime (state is kept between tab switches).
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<MainPage>();
            services.AddSingleton<AddSheetViewModel>();
            services.AddSingleton<HomeViewModel>();
            services.AddSingleton<HomeView>();
            services.AddSingleton<StatsViewModel>();
            services.AddSingleton<StatsView>();
            services.AddSingleton<FoodViewModel>();
            services.AddSingleton<FoodView>();
            services.AddSingleton<ProfileViewModel>();
            services.AddSingleton<ProfileView>();

            // Pushed pages start fresh each time.
            services.AddTransient<FoodSearchViewModel>();
            services.AddTransient<FoodSearchPage>();
            services.AddTransient<FoodEditorViewModel>();
            services.AddTransient<FoodEditorPage>();
            services.AddTransient<MealEditorViewModel>();
            services.AddTransient<MealEditorPage>();
            services.AddTransient<LogExerciseViewModel>();
            services.AddTransient<LogExercisePage>();
            services.AddTransient<PlannedExerciseEditorViewModel>();
            services.AddTransient<PlannedExercisePage>();
            services.AddTransient<SupplementEditorViewModel>();
            services.AddTransient<SupplementEditorPage>();
            services.AddTransient<MicronutrientsViewModel>();
            services.AddTransient<MicronutrientsPage>();
            services.AddTransient<PlanSetupViewModel>();
            services.AddTransient<PlanSetupPage>();
            services.AddTransient<ExerciseEditorViewModel>();
            services.AddTransient<ExerciseEditorPage>();
        }
    }
}
