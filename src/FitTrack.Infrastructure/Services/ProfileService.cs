using FitTrack.Application.Abstractions;
using FitTrack.Application.DTOs;
using FitTrack.Application.Exceptions;
using FitTrack.Application.Nutrition;
using FitTrack.Core.Entities;
using FitTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Infrastructure.Services;

public class ProfileService(AppDbContext db, INutritionCalculator calc) : IProfileService
{
    public async Task<ProfileResponse> GetAsync(Guid userId, CancellationToken ct = default)
    {
        var p = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, ct)
                ?? throw new NotFoundException("Profil bulunamadı. Önce onboarding bilgilerini gönderin.");
        return Map(p);
    }

    public async Task<ProfileResponse> UpsertAsync(Guid userId, UpsertProfileRequest r, CancellationToken ct = default)
    {
        var user = await db.Users.Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == userId, ct)
                   ?? throw new NotFoundException("Kullanıcı bulunamadı.");

        var profile = user.Profile;
        if (profile is null)
        {
            profile = new UserProfile { UserId = userId };
            db.UserProfiles.Add(profile);
        }

        profile.Gender = r.Gender!.Value;
        profile.Age = r.Age;
        profile.HeightCm = r.HeightCm;
        profile.WeightKg = r.WeightKg;
        profile.ActivityLevel = r.ActivityLevel!.Value;
        profile.Goal = r.Goal!.Value;
        profile.WeeklyWorkoutDays = r.WeeklyWorkoutDays;
        profile.UpdatedAtUtc = DateTime.UtcNow;

        // Faz 3: BMR/TDEE ve makro hedefleri profil kaydedilirken otomatik hesaplanır
        profile.ApplyTargets(profile.Calculate(calc));

        user.IsOnboarded = true;
        await db.SaveChangesAsync(ct);
        return Map(profile);
    }

    private static ProfileResponse Map(UserProfile p) => new(
        p.UserId, p.Gender, p.Age, p.HeightCm, p.WeightKg, p.ActivityLevel, p.Goal, p.WeeklyWorkoutDays,
        p.Bmr, p.Tdee, p.TargetCalories, p.TargetProteinG, p.TargetCarbsG, p.TargetFatG);
}
