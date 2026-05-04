using App.Pages;
using App.ViewModels;
using ApplicationLibrary.Scheduling;
using ApplicationLibrary.TrackingService;
using ApplicationServices.DailySummary;
using ApplicationServices.EventRouting.Services;
using Infrastructure.Persistence;
using Infrastructure.Services.Repositories;
using Infrastructure.Services.Repositories.EF;
using Infrastructure.Services.WebServices.OpenFoodFacts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Http;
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
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            builder.Services.AddDbContext<CalorieDbContext>(options =>
            {
                options.UseSqlite(connection);
            });

            builder.Services.AddHttpClient<StagingOFFClient>();

            builder.Services.AddScoped<IConsumableRepository, EFConsumableRepository>();
            builder.Services.AddScoped<IScheduleRespository, EFScheduleRepository>();
            builder.Services.AddScoped<ITrackingRepository, EFTrackingRepository>();
            builder.Services.AddScoped<IOpenFoodFactsClient, StagingOFFClient>();

            builder.Services.AddScoped<IEventBus, AsyncEventBus>();
            builder.Services.AddScoped<IDailySummaryService,DailySummaryService>();
            builder.Services.AddScoped<IScheduleService,MockScheduleService>();
            builder.Services.AddScoped<ITrackingService, DefaultTrackingService>();

            builder.Services.AddTransient<HomePageViewModel>();
            builder.Services.AddTransient<StatsPageViewModel>();
            
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<StatsPage>();

            Routing.RegisterRoute(nameof(HomePage), typeof(HomePage));
            Routing.RegisterRoute(nameof(StatsPage), typeof(StatsPage));
#if DEBUG
            builder.Logging.AddDebug();
#endif

            var app = builder.Build();

            using(var scope = app.Services.CreateScope())
            {
                var context = app.Services.GetRequiredService<CalorieDbContext>();
                context.Database.EnsureCreated();
            }

            return app;
        }
    }
}
