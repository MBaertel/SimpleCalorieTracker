using App.Handlers;
using App.Navigation;
using App.Resources.Themes;
using App.Services;
using App.Theming;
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
using ApplicationLibrary.Persistence.Supplements;
using ApplicationLibrary.Persistence.Tracking;
using ApplicationLibrary.TrackingService;
using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Services;
using Infrastructure.Persistence;
using Infrastructure.Services.Queries.EF;
using Infrastructure.Services.Repositories.EF;
using Infrastructure.Services.WebServices.OpenFoodFacts;
using Infrastructure.Services.WebServices.Usda;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace App
{
    public static class MauiProgram
    {
        private const string DataFolderName = "SimpleCalorieTracker";
        private const string DatabaseFileName = "calorietracker.db3";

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
                var context = scope.ServiceProvider.GetRequiredService<CalorieDbContext>();
                // Creates the database file on first start and upgrades it after schema changes.
                context.Database.Migrate();
                // The first day of use gets the default targets; earlier days have none (N/A).
                scope.ServiceProvider.GetRequiredService<IGoalService>().EnsureStartedAsync().GetAwaiter().GetResult();
                // Check-in reminders: set from the saved profile now, then kept up to date whenever it's saved.
                var profile = scope.ServiceProvider.GetRequiredService<IHealthPlanService>().GetProfileAsync().GetAwaiter().GetResult();
                _ = app.Services.GetRequiredService<CheckInReminders>().UpdateAsync(profile);
            }

            // The built-in raw-ingredient catalog (USDA), added once in the background (a few seconds on the very first start).
            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = app.Services.CreateScope();
                    await UsdaCatalogSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<CalorieDbContext>());
                }
                catch (Exception ex)
                {
                    // The app works without it; it is tried again on the next start.
                    System.Diagnostics.Debug.WriteLine($"Seeding the ingredient catalog failed: {ex}");
                }
            });

            // Recalculate the health plan whenever the weight log changes.
            app.Services.GetRequiredService<HealthPlanCoordinator>().Start();

            return app;
        }

        private static void AddBackend(IServiceCollection services)
        {
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(GetDataDirectory(), DatabaseFileName),
            }.ToString();

            services.AddDbContext<CalorieDbContext>(options =>
            {
                options.UseSqlite(connectionString);
            });

            // One clock for services and view models, so they agree on what "today" is.
            services.AddSingleton(TimeProvider.System);

            // Online food sources: packaged products and raw ingredients.
            services.AddSingleton<IFoodSourceSettings>(x => new PreferencesFoodSourceSettings(Preferences.Default));
            services.AddHttpClient<StagingOFFClient>();
            services.AddHttpClient<UsdaFoodDataClient>();
            services.AddTransient<IOnlineFoodDatabase>(x => x.GetRequiredService<StagingOFFClient>());
            services.AddTransient<IOnlineFoodDatabase>(x => x.GetRequiredService<UsdaFoodDataClient>());
            // Open Food Facts results seen before (up to 2000), searched first and found offline. Its own contexts,
            // so it can be written while a search is running on the shared one.
            var cacheOptions = new DbContextOptionsBuilder<CalorieDbContext>().UseSqlite(connectionString).Options;
            services.AddSingleton<IOnlineFoodCache>(_ => new EFOnlineFoodCache(() => new CalorieDbContext(cacheOptions)));

            // Write side
            services.AddScoped<IConsumableRepository, EFConsumableRepository>();
            services.AddScoped<ITrackingRepository, EFTrackingRepository>();
            services.AddScoped<IGoalRepository, EFGoalRepository>();
            services.AddScoped<IExercisePlanRepository, EFExercisePlanRepository>();
            services.AddScoped<ISupplementRepository, EFSupplementRepository>();
            services.AddScoped<IHealthProfileRepository, EFHealthProfileRepository>();
            services.AddScoped<IExerciseLibraryRepository, EFExerciseLibraryRepository>();
            // Read side
            services.AddScoped<IConsumableQueries, EFConsumableQueries>();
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
            services.AddScoped<ITrainingCheckInService, TrainingCheckInService>();
#if WINDOWS
            services.AddSingleton<IReminderScheduler, Platforms.Windows.WindowsReminderScheduler>();
#elif ANDROID
            services.AddSingleton<IReminderScheduler, Platforms.Android.AndroidReminderScheduler>();
#else
            services.AddSingleton<IReminderScheduler, NoReminders>();
#endif
            services.AddSingleton<CheckInReminders>();
            services.AddSingleton<HealthPlanCoordinator>();
            // The operations a future in-app assistant will call as tools.
            services.AddScoped<HealthPlanTools>();
        }

        /// <summary>Where the app keeps its data; created if missing.</summary>
        private static string GetDataDirectory()
        {
#if WINDOWS
            // The app ships unpackaged, where AppDataDirectory is named after assembly metadata; use a fixed folder instead:
            // %LOCALAPPDATA%\SimpleCalorieTracker
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DataFolderName);
#else
            // Private to the app (on Android: /data/data/<package>/files), removed when the app is uninstalled.
            var directory = FileSystem.AppDataDirectory;
#endif
            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void AddUi(IServiceCollection services)
        {
            // Themes: the first registered one is the default.
            services.AddSingleton(new ThemeDefinition("fresh", "Fresh", () => new DefaultLightTheme(), () => new DefaultDarkTheme()));
            services.AddSingleton(new ThemeDefinition("plum", "Plum", () => new PlumTheme()));
            services.AddSingleton(new ThemeDefinition("merlot", "Merlot", () => new MerlotLightTheme(), () => new MerlotDarkTheme()));
            services.AddSingleton(new ThemeDefinition("dusk", "Dusk", () => new DuskTheme()));
            services.AddSingleton(new ThemeDefinition("brass", "Brass", () => new BrassTheme()));
            services.AddSingleton(Preferences.Default);
            services.AddSingleton<ThemeService>();
            services.AddSingleton<IThemeService>(x => x.GetRequiredService<ThemeService>());
            services.AddSingleton<IUiDispatcher, MauiUiDispatcher>();

            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IDialogService, DialogService>();
#if ANDROID
            // The camera, via Google's code scanner; typing the number if it isn't available.
            services.AddSingleton<IBarcodeScanner, Platforms.Android.AndroidBarcodeScanner>();
#else
            services.AddSingleton<IBarcodeScanner, ManualBarcodeEntry>();
#endif
            services.AddSingleton<MealDraft>();
            services.AddSingleton<FoodActions>();
            services.AddSingleton<Onboarding>();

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
            services.AddPage<FoodSearchPage, FoodSearchViewModel>();
            services.AddPage<FoodEditorPage, FoodEditorViewModel>();
            services.AddPage<AmountPage, AmountViewModel>();
            services.AddPage<MealEditorPage, MealEditorViewModel>();
            services.AddPage<LogExercisePage, LogExerciseViewModel>();
            services.AddPage<PlannedExercisePage, PlannedExerciseEditorViewModel>();
            services.AddPage<SupplementEditorPage, SupplementEditorViewModel>();
            services.AddPage<MicronutrientsPage, MicronutrientsViewModel>();
            services.AddPage<PlanSetupPage, PlanSetupViewModel>();
            services.AddPage<ExerciseEditorPage, ExerciseEditorViewModel>();
            services.AddPage<CheckInPage, CheckInViewModel>();
            services.AddPage<LogSessionPage, LogSessionViewModel>();
        }
    }
}
