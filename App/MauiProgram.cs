using Infrastructure.Persistence;
using Infrastructure.Services.Repositories;
using Infrastructure.Services.Repositories.EF;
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
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.Services.AddDbContext<CalorieDbContext>(options =>
            {
                options.UseSqlite("Filename=app.db");
            });

            builder.Services.AddScoped<IConsumableRepository, EFConsumableRepository>();
            builder.Services.AddScoped<IScheduleRespository, EFScheduleRepository>();
            builder.Services.AddScoped<ITrackingRepository, EFTrackingRepository>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
