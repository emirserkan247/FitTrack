using FitTrack.Core.Enums;

namespace FitTrack.Application.Workout;

/// <summary>Bir antrenman günündeki hareket "yuvası" (ör. yatay itiş, dikey çekiş). Gerçek egzersiz sonradan seçilir.</summary>
public record ExerciseSlot(string Id, string Label, string MuscleGroup, int WgerCategoryId, bool IsCompound, string[] Fallbacks);

public record PlannedSlot(ExerciseSlot Slot, int Sets, int RepsMin, int RepsMax, int RestSeconds, string IntensityNote);

public record PlannedDay(int DayIndex, string Title, List<PlannedSlot> Slots);

public record WorkoutSkeleton(string SplitType, string Name, List<PlannedDay> Days);

public record ExerciseCandidate(int Id, string Name, string Category, IReadOnlyList<string> Equipment, IReadOnlyList<string> Muscles, string? NameTr = null);

/// <summary>Gün ve slot indeksleri 0 tabanlıdır.</summary>
public record SlotSelection(int DayIndex, int SlotIndex, int? ExerciseId, string Name, string? Cue, string? NameTr = null);

public interface IExerciseCatalog
{
    /// <summary>wger kategorisine göre İngilizce egzersiz adayları. Hata durumunda boş liste döner.</summary>
    Task<IReadOnlyList<ExerciseCandidate>> GetByCategoryAsync(int wgerCategoryId, CancellationToken ct = default);
}

public interface IExerciseSelector
{
    /// <summary>LLM ile slotlara en uygun egzersizleri seçer. Servis kullanılamıyorsa null döner (kural tabanlı yedek devreye girer).</summary>
    Task<IReadOnlyList<SlotSelection>?> SelectAsync(
        WorkoutSkeleton skeleton,
        IReadOnlyDictionary<int, IReadOnlyList<ExerciseCandidate>> candidatesByCategory,
        FitnessGoal goal, Gender gender, CancellationToken ct = default);
}

public static class WgerCategories
{
    public const int Arms = 8, Legs = 9, Abs = 10, Chest = 11, Back = 12, Shoulders = 13, Calves = 14;
}

/// <summary>
/// Bilimsel antrenman iskeleti: split seçimi (gün sayısına göre) + set/tekrar/dinlenme (hedefe göre).
/// Tamamen deterministik C# kuralları; LLM sadece slotlara egzersiz seçer, set/tekrar değiştiremez.
/// </summary>
public static class WorkoutSkeletonBuilder
{
    private static ExerciseSlot S(string id, string label, string muscle, int cat, bool compound, params string[] fb)
        => new(id, label, muscle, cat, compound, fb);

    private static readonly Dictionary<string, ExerciseSlot> Slots = new[]
    {
        S("squat", "Squat paterni (diz baskın)", "Quadriceps/Glutes", WgerCategories.Legs, true, "Squats", "Leg Press", "Goblet Squat"),
        S("hinge", "Kalça menteşesi (hamstring/glute)", "Hamstrings/Glutes", WgerCategories.Legs, true, "Romanian Deadlift", "Deadlift", "Stiff-legged Deadlifts"),
        S("lunge", "Tek bacak / lunge", "Quadriceps/Glutes", WgerCategories.Legs, true, "Lunges", "Bulgarian Split Squat", "Walking Lunges"),
        S("legcurl", "Hamstring izolasyon", "Hamstrings", WgerCategories.Legs, false, "Leg Curls", "Lying Leg Curls"),
        S("legext", "Quadriceps izolasyon", "Quadriceps", WgerCategories.Legs, false, "Leg Extension"),
        S("calf", "Baldır", "Calves", WgerCategories.Calves, false, "Standing Calf Raises", "Calf Raises"),
        S("chestpress", "Yatay itiş (göğüs)", "Chest", WgerCategories.Chest, true, "Bench Press", "Dumbbell Bench Press", "Push-ups"),
        S("inclinepress", "Eğimli itiş (üst göğüs)", "Upper Chest", WgerCategories.Chest, true, "Incline Bench Press", "Incline Dumbbell Press"),
        S("chestfly", "Göğüs izolasyon", "Chest", WgerCategories.Chest, false, "Cable Fly", "Dumbbell Fly", "Butterfly"),
        S("row", "Yatay çekiş (sırt)", "Back", WgerCategories.Back, true, "Barbell Row", "Seated Cable Rows", "One Arm Dumbbell Row"),
        S("vertpull", "Dikey çekiş (lat)", "Lats", WgerCategories.Back, true, "Pull-ups", "Lat Pulldown", "Chin-ups"),
        S("shoulderpress", "Dikey itiş (omuz)", "Shoulders", WgerCategories.Shoulders, true, "Overhead Press", "Dumbbell Shoulder Press", "Shoulder Press"),
        S("lateral", "Yan omuz izolasyon", "Side Delts", WgerCategories.Shoulders, false, "Lateral Raises", "Dumbbell Lateral Raise"),
        S("reardelt", "Arka omuz / üst sırt", "Rear Delts", WgerCategories.Shoulders, false, "Face Pull", "Reverse Fly", "Rear Delt Fly"),
        S("biceps", "Biceps", "Biceps", WgerCategories.Arms, false, "Barbell Curl", "Dumbbell Curl", "Hammer Curls"),
        S("triceps", "Triceps", "Triceps", WgerCategories.Arms, false, "Triceps Pushdown", "Skull Crusher", "Triceps Extensions"),
        S("core", "Karın / core", "Abs", WgerCategories.Abs, false, "Plank", "Hanging Leg Raises", "Crunches"),
    }.ToDictionary(x => x.Id);

    private static List<string> Day(params string[] ids) => ids.ToList();

    // Gün sayısına göre split. 2-3 gün: Full Body, 4: Upper/Lower, 5: PPL + Upper/Lower, 6: PPL x2.
    private static (string SplitType, string Name, (string Title, List<string> Slots)[] Days) PickSplit(int days) => days switch
    {
        2 => ("FullBody", "2 Günlük Full Body", new[]
        {
            ("Full Body A", Day("squat", "chestpress", "row", "shoulderpress", "legcurl", "core")),
            ("Full Body B", Day("hinge", "inclinepress", "vertpull", "lunge", "biceps", "triceps"))
        }),
        3 => ("FullBody", "3 Günlük Full Body", new[]
        {
            ("Full Body A", Day("squat", "chestpress", "row", "shoulderpress", "legcurl", "core")),
            ("Full Body B", Day("hinge", "inclinepress", "vertpull", "lateral", "biceps", "triceps")),
            ("Full Body C", Day("lunge", "chestpress", "row", "reardelt", "legext", "calf"))
        }),
        4 => ("UpperLower", "4 Günlük Upper/Lower", new[]
        {
            ("Upper A", Day("chestpress", "row", "shoulderpress", "vertpull", "biceps", "triceps")),
            ("Lower A", Day("squat", "hinge", "legcurl", "calf", "core")),
            ("Upper B", Day("inclinepress", "vertpull", "row", "lateral", "chestfly", "reardelt")),
            ("Lower B", Day("hinge", "lunge", "legext", "legcurl", "calf"))
        }),
        5 => ("PPL_UpperLower", "5 Günlük Push/Pull/Legs + Upper/Lower", new[]
        {
            ("Push", Day("chestpress", "shoulderpress", "inclinepress", "lateral", "triceps")),
            ("Pull", Day("vertpull", "row", "reardelt", "biceps", "core")),
            ("Legs", Day("squat", "hinge", "legext", "legcurl", "calf")),
            ("Upper", Day("inclinepress", "row", "shoulderpress", "vertpull", "biceps", "triceps")),
            ("Lower", Day("hinge", "lunge", "legcurl", "calf", "core"))
        }),
        _ => ("PPL", "6 Günlük Push/Pull/Legs (x2)", new[]
        {
            ("Push A", Day("chestpress", "shoulderpress", "inclinepress", "lateral", "triceps")),
            ("Pull A", Day("vertpull", "row", "reardelt", "biceps", "core")),
            ("Legs A", Day("squat", "hinge", "legext", "legcurl", "calf")),
            ("Push B", Day("inclinepress", "shoulderpress", "chestfly", "lateral", "triceps")),
            ("Pull B", Day("row", "vertpull", "reardelt", "biceps", "core")),
            ("Legs B", Day("hinge", "lunge", "legcurl", "legext", "calf"))
        })
    };

    public static WorkoutSkeleton Build(FitnessGoal goal, int weeklyDays)
    {
        weeklyDays = Math.Clamp(weeklyDays, 2, 6);
        var (split, name, days) = PickSplit(weeklyDays);

        var planned = days.Select((d, i) =>
        {
            var firstCompoundSeen = false;
            var slots = d.Slots.Select(id =>
            {
                var slot = Slots[id];
                var isMain = slot.IsCompound && !firstCompoundSeen;
                if (slot.IsCompound) firstCompoundSeen = true;
                return Prescribe(slot, goal, weeklyDays, isMain);
            }).ToList();
            return new PlannedDay(i, d.Title, slots);
        }).ToList();

        return new WorkoutSkeleton(split, $"{name} – {GoalTitle(goal)}", planned);
    }

    private static PlannedSlot Prescribe(ExerciseSlot slot, FitnessGoal goal, int weeklyDays, bool mainLift)
    {
        int sets, min, max, rest;
        string note;

        switch (goal)
        {
            case FitnessGoal.StrengthGain:
                if (mainLift) { sets = 5; min = 3; max = 5; rest = 240; note = "Ana hareket: RPE 8 (2 tekrar rezerv), set başına tam dinlenme."; }
                else if (slot.IsCompound) { sets = 4; min = 5; max = 8; rest = 150; note = "Yardımcı bileşik: RPE 7-8."; }
                else { sets = 3; min = 8; max = 12; rest = 90; note = "İzolasyon: 1-2 tekrar rezerv."; }
                break;
            case FitnessGoal.MuscleGain:
                if (slot.IsCompound) { sets = 4; min = 6; max = 10; rest = 120; note = "Hipertrofi: 1-2 tekrar rezervle; üst tekrar aralığına ulaşınca ağırlık artır."; }
                else { sets = 3; min = 10; max = 15; rest = 75; note = "İzolasyon: son sette 0-1 tekrar rezerv."; }
                break;
            case FitnessGoal.FatLoss:
                // Açıkta kası korumak için yoğunluğu koru, hacmi makul tut
                if (slot.IsCompound) { sets = 3; min = 6; max = 10; rest = 120; note = "Kas koruma: ağır tut, ağırlığı düşürme; 1-2 tekrar rezerv."; }
                else { sets = 3; min = 12; max = 15; rest = 60; note = "İzolasyon: kısa dinlenme, 1 tekrar rezerv."; }
                break;
            default: // Form koruma
                if (slot.IsCompound) { sets = 3; min = 8; max = 12; rest = 90; note = "Form koruma: 2-3 tekrar rezerv."; }
                else { sets = 2; min = 10; max = 15; rest = 60; note = "Düşük hacimli idame: 2 tekrar rezerv."; }
                break;
        }

        // Düşük frekansta (2 gün) seans başı hacmi artır; çok yüksek frekansta (6 gün) izolasyon hacmini azalt.
        if (weeklyDays <= 2 && slot.IsCompound) sets += 1;
        if (weeklyDays >= 6 && !slot.IsCompound) sets = Math.Max(2, sets - 1);

        return new PlannedSlot(slot, sets, min, max, rest, note);
    }

    private static string GoalTitle(FitnessGoal g) => g switch
    {
        FitnessGoal.FatLoss => "Yağ Yakımı",
        FitnessGoal.MuscleGain => "Kas Kazanımı",
        FitnessGoal.StrengthGain => "Güç Artışı",
        _ => "Form Koruma"
    };
}

