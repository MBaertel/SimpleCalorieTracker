using App.Pages;
using CalorieTracker.Application.Common;
using CalorieTracker.Application.Foods;
using CalorieTracker.Application.Goals;
using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.Preferences;
using CalorieTracker.Application.Tracking;
using CalorieTracker.Application.ViewModels;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Infrastructure.FoodResolution;
using CalorieTracker.Infrastructure.FoodResolution.Providers;
using CalorieTracker.Infrastructure.Persistence;
using CalorieTracker.Infrastructure.Services.Repositories.EF;
using CalorieTracker.MauiApp.Overlays;
using CalorieTracker.MauiApp.Services;
using CalorieTracker.MauiApp.Types.Actions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace App
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseSkiaSharp()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            builder.Services.AddDbContext<CalorieDbContext>(options =>
            {
                options.UseSqlite(connection);
            });

            builder.Services.AddScoped<IFoodProvider, OpenFoodFactsProvider>();
            builder.Services.AddHttpClient<IFoodProvider,UsdaProvider>();
            builder.Services.AddSingleton<IFoodResolutionCache, MemoryFoodResolutionCache>();
            builder.Services.AddScoped<IFoodResolver, CentralFoodResolver>();

            builder.Services.AddScoped<IConsumableRepository, EFConsumableRepository>();
            builder.Services.AddScoped<IScheduleRepository,   EFScheduleRepository>();
            builder.Services.AddScoped<ITrackingRepository,   EFTrackingRepository>();

            builder.Services.AddSingleton<IEventBus, AsyncEventBus>();
            builder.Services.AddScoped<IGoalService, GoalService>();
            builder.Services.AddScoped<ITrackingService, TrackingService>();
            builder.Services.AddScoped<IPreferenceManager, PreferenceService>();
            builder.Services.AddScoped<IFoodService, FoodService>();

            builder.Services.AddTransient<HomePageViewModel>();
            builder.Services.AddTransient<StatsPageViewModel>();
            builder.Services.AddTransient<FoodPageViewModel>();

            builder.Services.AddScoped<ConfigureSchedulePageViewModel>();

            builder.Services.AddTransient<ActionMenuViewModel>();
            builder.Services.AddTransient<IAction, AddWeightAction>();
            builder.Services.AddTransient<IAction, AddIntakeAction>();
            builder.Services.AddTransient<IAction, AddExcersizeAction>();

            builder.Services.AddTransient<AppFramePage>();
            builder.Services.AddTransient<ITabPage, HomePage>();
            builder.Services.AddTransient<ITabPage, StatsPage>();
            builder.Services.AddTransient<ITabPage, FoodPage>();
            builder.Services.AddTransient<ITabPage, SettingsPage>();

            builder.Services.AddScoped<ActionMenuOverlay>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            var app = builder.Build();

            //Init Database
            using(var scope = app.Services.CreateScope())
            {
                var context = app.Services.GetRequiredService<CalorieDbContext>();
                context.Database.EnsureCreated();
            }

            return app;
        }
    }
}
