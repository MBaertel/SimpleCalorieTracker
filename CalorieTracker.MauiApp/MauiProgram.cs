using App.Pages;
using CalorieTracker.Application.Common;
using CalorieTracker.Application.Goals;
using CalorieTracker.Application.Navigation;
using CalorieTracker.Application.Tracking;
using CalorieTracker.Application.ViewModels;
using CalorieTracker.Domain.Repositories;
using CalorieTracker.Infrastructure.FoodResolution.Providers;
using CalorieTracker.Infrastructure.Persistence;
using CalorieTracker.Infrastructure.Services.Repositories.EF;
using CalorieTracker.MauiApp.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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

            builder.Services.AddHttpClient<OpenFoodFactsProvider>();
            builder.Services.AddHttpClient<UsdaProvider>();

            builder.Services.AddScoped<IConsumableRepository, EFConsumableRepository>();
            builder.Services.AddScoped<IScheduleRepository,   EFScheduleRepository>();
            builder.Services.AddScoped<ITrackingRepository,   EFTrackingRepository>();

            builder.Services.AddScoped<IEventBus, AsyncEventBus>();
            builder.Services.AddScoped<IGoalService, GoalService>();
            builder.Services.AddScoped<ITrackingService, TrackingService>();
            builder.Services.AddScoped<INavigationService, MauiNavigationService>();

            builder.Services.AddScoped<PreferenceService>();

            builder.Services.AddTransient<HomePageViewModel>();
            builder.Services.AddTransient<StatsPageViewModel>();

            builder.Services.AddTransient<AppFramePage>();
            builder.Services.AddTransient<ITabPage, HomePage>();
            builder.Services.AddTransient<ITabPage, StatsPage>();
            builder.Services.AddTransient<ITabPage, FoodPage>();
            builder.Services.AddTransient<ITabPage, SettingsPage>();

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

            //Register Routes
            using (var scope = app.Services.CreateScope())
            {
                var tabPages = app.Services.GetServices<ITabPage>();
                foreach (var page in tabPages)
                {
                    page.Register();
                }
            }


            return app;
        }
    }
}
