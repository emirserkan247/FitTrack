using FitTrack.Application;
using FitTrack.Application.DTOs;
using FitTrack.Application.Exceptions;
using FitTrack.Application.Workout;
using FitTrack.Core.Entities;
using FitTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Infrastructure.Services;

public class WorkoutPlanService(AppDbContext db, IExerciseCatalog catalog, IExerciseSelector selector) : IWorkoutPlanService
{
    private const int MaxInactivePlansKept = 5;

    public async Task<WorkoutPlanDto> GenerateAsync(Guid userId, bool useAi, CancellationToken ct = default)
    {
        var profile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct)
                      ?? throw new NotFoundException("Profil bulunamadı. Önce onboarding bilgilerini gönderin.");

        // 1) Bilimsel iskelet (tamamen C# kuralları)
        var skeleton = WorkoutSkeletonBuilder.Build(profile.Goal, profile.WeeklyWorkoutDays);

        // 2) wger'den egzersiz adayları (kategori başına, önbellekli)
        var categories = skeleton.Days.SelectMany(d => d.Slots).Select(s => s.Slot.WgerCategoryId).Distinct().ToList();
        var candidates = new Dictionary<int, IReadOnlyList<ExerciseCandidate>>();
        foreach (var c in categories)
            candidates[c] = await catalog.GetByCategoryAsync(c, ct);
        var wgerAvailable = candidates.Values.Any(v => v.Count > 0);

        // 3) Gemini ile slot → egzersiz seçimi (başarısızsa kural tabanlı yedek)
        IReadOnlyList<SlotSelection>? ai = null;
        if (useAi && wgerAvailable)
            ai = await selector.SelectAsync(skeleton, candidates, profile.Goal, profile.Gender, ct);

        var aiMap = (ai ?? Array.Empty<SlotSelection>())
            .GroupBy(s => (s.DayIndex, s.SlotIndex)).ToDictionary(g => g.Key, g => g.First());

        var plan = new WorkoutPlan
        {
            UserId = userId,
            Name = skeleton.Name,
            SplitType = skeleton.SplitType,
            IsActive = true
        };

        var aiUsed = 0;
        var planNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var day in skeleton.Days)
        {
            var usedIds = new HashSet<int>();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dayEntity = new WorkoutDay { DayIndex = day.DayIndex + 1, Title = day.Title };

            for (var i = 0; i < day.Slots.Count; i++)
            {
                var p = day.Slots[i];
                var pool = candidates.GetValueOrDefault(p.Slot.WgerCategoryId) ?? Array.Empty<ExerciseCandidate>();

                string? name = null; int? wgerId = null; string? cue = null;

                if (aiMap.TryGetValue((day.DayIndex, i), out var sel) && sel.ExerciseId is { } id)
                {
                    var match = pool.FirstOrDefault(c => c.Id == id);
                    if (match is not null && usedIds.Add(match.Id) && usedNames.Add(match.Name))
                    {
                        name = match.Name; wgerId = match.Id; cue = sel.Cue; aiUsed++;
                    }
                }

                if (name is null)
                {
                    (name, wgerId) = ResolveFallback(p.Slot, pool, usedIds, usedNames, planNames);
                }

                planNames.Add(name!);

                var notes = p.IntensityNote + (string.IsNullOrWhiteSpace(cue) ? "" : $" İpucu: {cue}");
                dayEntity.Exercises.Add(new WorkoutExercise
                {
                    Order = i + 1,
                    Name = name!,
                    NameTr = null,
                    MuscleGroup = p.Slot.MuscleGroup,
                    Sets = p.Sets,
                    RepsMin = p.RepsMin,
                    RepsMax = p.RepsMax,
                    RestSeconds = p.RestSeconds,
                    Notes = notes,
                    WgerExerciseId = wgerId
                });
            }
            plan.Days.Add(dayEntity);
        }

        plan.GeneratedBy = aiUsed > 0 ? "Rules+Wger+Gemini" : wgerAvailable ? "Rules+Wger" : "Rules";

        // 4) Eski aktif planı pasifleştir, yenisini kaydet, eski pasifleri buda
        await db.WorkoutPlans.Where(w => w.UserId == userId && w.IsActive)
            .ExecuteUpdateAsync(s => s.SetProperty(w => w.IsActive, false), ct);

        db.WorkoutPlans.Add(plan);
        await db.SaveChangesAsync(ct);

        var stale = await db.WorkoutPlans.Where(w => w.UserId == userId && !w.IsActive)
            .OrderByDescending(w => w.CreatedAtUtc).Skip(MaxInactivePlansKept).Select(w => w.Id).ToListAsync(ct);
        if (stale.Count > 0)
            await db.WorkoutPlans.Where(w => stale.Contains(w.Id)).ExecuteDeleteAsync(ct);

        return Map(plan);
    }

    public async Task<WorkoutPlanDto> GetActiveAsync(Guid userId, CancellationToken ct = default)
    {
        var plan = await db.WorkoutPlans.AsNoTracking()
            .Include(p => p.Days).ThenInclude(d => d.Exercises)
            .AsSplitQuery()
            .Where(p => p.UserId == userId && p.IsActive)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Aktif antrenman programı yok. POST /api/workout/generate ile oluşturun.");
        return Map(plan);
    }

    private static readonly string[] BadVariantWords = { "isometric", "trx", "band", "ring", "machine assisted", "kneeling", "reverse grip" };

    /// <summary>
    /// Kural tabanlı seçim: önce plan genelinde henüz kullanılmamış yedek adlar (çeşitlilik), sonra kullanılmışlar.
    /// Eşleşme sırası: tam ad → ad ile başlayan (egzotik varyantlar hariç) → wger'de bulunamazsa düz ad (ID'siz).
    /// </summary>
    private static (string Name, int? WgerId) ResolveFallback(ExerciseSlot slot, IReadOnlyList<ExerciseCandidate> pool,
        HashSet<int> usedIds, HashSet<string> usedNames, HashSet<string> planNames)
    {
        var ordered = slot.Fallbacks.Where(f => !planNames.Contains(f)).Concat(slot.Fallbacks.Where(f => planNames.Contains(f)));

        foreach (var fb in ordered)
        {
            var match = pool.FirstOrDefault(c => c.Name.Equals(fb, StringComparison.OrdinalIgnoreCase) && !usedIds.Contains(c.Id))
                        ?? pool.FirstOrDefault(c => c.Name.StartsWith(fb, StringComparison.OrdinalIgnoreCase)
                                                    && !usedIds.Contains(c.Id)
                                                    && !BadVariantWords.Any(w => c.Name.Contains(w, StringComparison.OrdinalIgnoreCase)));
            if (match is not null && usedNames.Add(match.Name))
            {
                usedIds.Add(match.Id);
                return (match.Name, match.Id);
            }
            if (match is null && usedNames.Add(fb))
                return (fb, null);
        }
        var label = slot.Fallbacks[0];
        usedNames.Add(label);
        return (label, null);
    }

    private static WorkoutPlanDto Map(WorkoutPlan p) => new(
        p.Id, p.Name, p.SplitType, p.GeneratedBy, p.IsActive, p.CreatedAtUtc,
        p.Days.OrderBy(d => d.DayIndex).Select(d => new WorkoutDayDto(
            d.Id, d.DayIndex, d.Title,
            d.Exercises.OrderBy(e => e.Order).Select(e => new WorkoutExerciseDto(
                e.Id, e.Order, e.Name, e.NameTr, e.MuscleGroup, e.Sets, e.RepsMin, e.RepsMax, e.RestSeconds, e.Notes, e.WgerExerciseId)).ToList()
        )).ToList());
}


