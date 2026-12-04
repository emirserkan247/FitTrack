using FitTrack.Application;
using FitTrack.Application.Abstractions;
using FitTrack.Application.Workout;
using FitTrack.Infrastructure.Persistence;
using FitTrack.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FitTrack.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("DefaultConnection")
                 ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection tanımlı değil.");

        services.AddDbContext<AppDbContext>(opt =>
            opt.UseNpgsql(cs, npg =>
            {
                npg.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                // Neon free tier uyuyan compute'u uyandırırken geçici hatalara karşı
                npg.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
            }));

        services.AddApplication();
        services.AddMemoryCache();

        services.Configure<JwtSettings>(config.GetSection(JwtSettings.SectionName));
        services.Configure<GeminiSettings>(config.GetSection(GeminiSettings.SectionName));
        services.Configure<WgerSettings>(config.GetSection(WgerSettings.SectionName));

        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<INutritionService, NutritionService>();
        services.AddScoped<IWorkoutPlanService, WorkoutPlanService>();

        var wger = config.GetSection(WgerSettings.SectionName).Get<WgerSettings>() ?? new WgerSettings();
        services.AddHttpClient<IExerciseCatalog, WgerExerciseCatalog>(c =>
        {
            c.BaseAddress = new Uri(wger.BaseUrl.TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(30);
            c.DefaultRequestHeaders.UserAgent.ParseAdd("FitTrack/1.0");
            if (!string.IsNullOrWhiteSpace(wger.ApiToken) && !wger.ApiToken.StartsWith('<'))
                c.DefaultRequestHeaders.Authorization = new("Token", wger.ApiToken);
        });

        services.AddHttpClient<IExerciseSelector, GeminiExerciseSelector>(c => c.Timeout = TimeSpan.FromSeconds(90));

        // Faz 4: besin arama (Open Food Facts), fotoğraftan kalori (Gemini Vision), günlük kayıt
        var off = config.GetSection(OpenFoodFactsSettings.SectionName).Get<OpenFoodFactsSettings>() ?? new OpenFoodFactsSettings();
        services.AddHttpClient<IFoodDatabase, OpenFoodFactsClient>(c =>
        {
            c.BaseAddress = new Uri(off.SearchBaseUrl.TrimEnd('/') + "/");
            c.Timeout = TimeSpan.FromSeconds(20);
            var ua = !string.IsNullOrWhiteSpace(off.UserAgent) && !off.UserAgent.Contains('<') ? off.UserAgent : "FitTrack/1.0";
            c.DefaultRequestHeaders.UserAgent.ParseAdd(ua);
        });
        services.AddHttpClient<IFoodPhotoAnalyzer, GeminiFoodPhotoAnalyzer>(c => c.Timeout = TimeSpan.FromSeconds(60));
        services.AddScoped<IFoodLogService, FoodLogService>();

        return services;
    }
}
