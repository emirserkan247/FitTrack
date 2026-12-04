using FitTrack.Application.DTOs;
using FitTrack.Core.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace FitTrack.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<Nutrition.INutritionCalculator, Nutrition.NutritionCalculator>();
        return services;
    }
}

public interface INutritionService
{
    Task<NutritionPlanResponse> GetPlanAsync(Guid userId, int mealsPerDay, MacroStyle style, CancellationToken ct = default);
    /// <summary>Kayıtlı profil verisinden BMR/TDEE/makro hedeflerini yeniden hesaplayıp profile yazar.</summary>
    Task<NutritionPlanResponse> RecalculateAsync(Guid userId, CancellationToken ct = default);
}

public interface IWorkoutPlanService
{
    /// <summary>İlk üretim ve güncelleme: eski aktif planı pasifleştirip yenisini üretir.</summary>
    Task<WorkoutPlanDto> GenerateAsync(Guid userId, bool useAi, CancellationToken ct = default);
    Task<WorkoutPlanDto> GetActiveAsync(Guid userId, CancellationToken ct = default);
}
