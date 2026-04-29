using Infrastructure.Persistence;
using Infrastructure.Services.Repositories;
using Infrastructure.Services.Repositories.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Http;
using ApplicationServices.DailySummary;
using App.ViewModels;
using ApplicationServices.EventRouting.Services;
using Infrastructure.Services.WebServices.OpenFoodFacts;
using ApplicationLibrary.Scheduling;
using ApplicationLibrary.TrackingService;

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

            builder.Services.AddDbContext<CalorieDbContext>(options =>
            {
                options.UseSqlite("Filename=app.db");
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

            builder.Services.AddTransient<MainPageViewModel>();
            builder.Services.AddTransient<MainPage>();

            Routing.RegisterRoute(nameof(MainPage), typeof(MainPage));
#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
