using FitTrack.Application;
using FitTrack.Application.DTOs;
using FitTrack.Application.Exceptions;
using FitTrack.Application.Nutrition;
using FitTrack.Core.Entities;
using FitTrack.Core.Enums;
using FitTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Infrastructure.Services;

public static class UserProfileExtensions
{
    public static void ApplyTargets(this UserProfile p, NutritionTargets t)
    {
        p.Bmr = t.Bmr;
        p.Tdee = t.Tdee;
        p.TargetCalories = t.Primary.Calories;
        p.TargetProteinG = t.Primary.ProteinG;
        p.TargetCarbsG = t.Primary.CarbsG;
        p.TargetFatG = t.Primary.FatG;
    }

    public static NutritionTargets Calculate(this UserProfile p, INutritionCalculator calc)
        => calc.Calculate(p.Gender, p.Age, p.HeightCm, p.WeightKg, p.ActivityLevel, p.Goal);
}

public class NutritionService(AppDbContext db, INutritionCalculator calc) : INutritionService
{
    public async Task<NutritionPlanResponse> GetPlanAsync(Guid userId, int mealsPerDay, MacroStyle style, CancellationToken ct = default)
    {
        var profile = await LoadProfile(userId, track: false, ct);
        return Build(profile, mealsPerDay, style);
    }

    public async Task<NutritionPlanResponse> RecalculateAsync(Guid userId, CancellationToken ct = default)
    {
        var profile = await LoadProfile(userId, track: true, ct);
        profile.ApplyTargets(profile.Calculate(calc));
        profile.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Build(profile, 4, MacroStyle.Balanced);
    }

    private async Task<UserProfile> LoadProfile(Guid userId, bool track, CancellationToken ct)
    {
        var q = track ? db.UserProfiles : db.UserProfiles.AsNoTracking();
        return await q.FirstOrDefaultAsync(x => x.UserId == userId, ct)
               ?? throw new NotFoundException("Profil bulunamadı. Önce onboarding bilgilerini gönderin.");
    }

    private NutritionPlanResponse Build(UserProfile profile, int mealsPerDay, MacroStyle style)
    {
        if (mealsPerDay is < 3 or > 5) throw new ValidationAppException("mealsPerDay 3 ile 5 arasında olmalı.");

        var t = profile.Calculate(calc);
        var options = calc.BuildOptions(t, profile.WeightKg);
        var chosen = options.FirstOrDefault(o => o.Style == style) ?? options[0];

        return new NutritionPlanResponse(
            profile.Goal, t.Bmr, t.Tdee, t.CalorieAdjustmentPercent, t.ProteinPerKg,
            "Mifflin-St Jeor BMR × aktivite çarpanı = TDEE; hedefe göre kalori ayarı; protein g/kg, yağ ≥ 0.6 g/kg, kalan karbonhidrat.",
            chosen.Style, chosen.Macros, options, mealsPerDay, calc.DistributeMeals(chosen.Macros, mealsPerDay));
    }
}
