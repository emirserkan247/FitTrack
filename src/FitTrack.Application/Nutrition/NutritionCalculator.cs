using FitTrack.Core.Enums;

namespace FitTrack.Application.Nutrition;

public record MacroTargets(decimal Calories, decimal ProteinG, decimal CarbsG, decimal FatG);

public record NutritionTargets(
    decimal Bmr,
    decimal Tdee,
    decimal CalorieAdjustmentPercent,
    decimal ProteinPerKg,
    MacroTargets Primary);

public record MacroOption(MacroStyle Style, string Title, string Description, MacroTargets Macros);

public record MealSlot(string Name, decimal SharePercent, MacroTargets Macros);

public interface INutritionCalculator
{
    /// <summary>Mifflin-St Jeor BMR → TDEE → hedefe göre kalori ve makro hedefleri.</summary>
    NutritionTargets Calculate(Gender gender, int age, decimal heightCm, decimal weightKg,
        ActivityLevel activity, FitnessGoal goal);

    IReadOnlyList<MacroOption> BuildOptions(NutritionTargets targets, decimal weightKg);

    IReadOnlyList<MealSlot> DistributeMeals(MacroTargets macros, int mealsPerDay);
}

public class NutritionCalculator : INutritionCalculator
{
    // Harris-Benedict / Katch aktivite çarpanları (standart TDEE tablosu)
    private static readonly Dictionary<ActivityLevel, decimal> ActivityFactors = new()
    {
        [ActivityLevel.Sedentary] = 1.2m,
        [ActivityLevel.LightlyActive] = 1.375m,
        [ActivityLevel.ModeratelyActive] = 1.55m,
        [ActivityLevel.VeryActive] = 1.725m,
        [ActivityLevel.ExtraActive] = 1.9m
    };

    public NutritionTargets Calculate(Gender gender, int age, decimal heightCm, decimal weightKg,
        ActivityLevel activity, FitnessGoal goal)
    {
        // Mifflin-St Jeor: 10*kg + 6.25*cm - 5*yaş + (erkek +5 / kadın -161)
        var bmr = 10m * weightKg + 6.25m * heightCm - 5m * age + (gender == Gender.Male ? 5m : -161m);
        var tdee = bmr * ActivityFactors[activity];

        // Kalori ayarı: yağ yakımı -%20 (≈ haftada %0.5-0.75 vücut ağırlığı kaybı), kas +%10 (yavaş "lean bulk"),
        // güç +%5, form koruma 0.
        var adjustment = goal switch
        {
            FitnessGoal.FatLoss => -0.20m,
            FitnessGoal.MuscleGain => 0.10m,
            FitnessGoal.StrengthGain => 0.05m,
            _ => 0m
        };

        var target = tdee * (1 + adjustment);

        // Güvenlik tabanı: yağ yakımında aşırı düşük kaloriyi engelle (erkek 1500 / kadın 1200 kcal)
        if (goal == FitnessGoal.FatLoss)
        {
            var floor = gender == Gender.Male ? 1500m : 1200m;
            if (target < floor) target = Math.Min(tdee, floor);
        }

        target = Math.Round(target / 10m) * 10m;
        var effectiveAdj = tdee == 0 ? 0 : Math.Round((target / tdee - 1) * 100m, 1);

        // Protein (g/kg): kesim sırasında kas korumak için en yüksek (Helms 2014, Morton 2018)
        var proteinPerKg = goal switch
        {
            FitnessGoal.FatLoss => 2.2m,
            FitnessGoal.MuscleGain => 2.0m,
            FitnessGoal.StrengthGain => 1.8m,
            _ => 1.6m
        };

        var primary = BuildMacros(target, weightKg, proteinPerKg, 0.25m);
        return new NutritionTargets(Math.Round(bmr, 1), Math.Round(tdee, 1), effectiveAdj, proteinPerKg, primary);
    }

    public IReadOnlyList<MacroOption> BuildOptions(NutritionTargets t, decimal weightKg)
    {
        var kcal = t.Primary.Calories;
        var highProteinPpk = Math.Min(t.ProteinPerKg + 0.4m, 2.6m);

        return new List<MacroOption>
        {
            new(MacroStyle.Balanced, "Dengeli",
                "Bilimsel varsayılan: yüksek protein, yağ ≈ %25 kalori, kalan karbonhidrat.",
                t.Primary),
            new(MacroStyle.HighProteinLowCarb, "Yüksek Protein / Düşük Karbonhidrat",
                "Tokluk ve kas koruma odaklı; yağ ≈ %30, karbonhidrat daha düşük.",
                BuildMacros(kcal, weightKg, highProteinPpk, 0.30m)),
            new(MacroStyle.HighCarbPerformance, "Yüksek Karbonhidrat / Performans",
                "Antrenman performansı odaklı; yağ ≈ %20 (min 0.6 g/kg), karbonhidrat yüksek.",
                BuildMacros(kcal, weightKg, t.ProteinPerKg, 0.20m))
        };
    }

    public IReadOnlyList<MealSlot> DistributeMeals(MacroTargets m, int mealsPerDay)
    {
        (string Name, decimal Share)[] layout = mealsPerDay switch
        {
            3 => [("Kahvaltı", 30), ("Öğle", 40), ("Akşam", 30)],
            5 => [("Kahvaltı", 25), ("Ara Öğün 1", 10), ("Öğle", 30), ("Ara Öğün 2", 10), ("Akşam", 25)],
            _ => [("Kahvaltı", 25), ("Öğle", 30), ("Ara Öğün", 15), ("Akşam", 30)]
        };

        return layout.Select(x =>
        {
            var f = x.Share / 100m;
            return new MealSlot(x.Name, x.Share, new MacroTargets(
                Math.Round(m.Calories * f), Math.Round(m.ProteinG * f), Math.Round(m.CarbsG * f), Math.Round(m.FatG * f)));
        }).ToList();
    }

    private static MacroTargets BuildMacros(decimal kcal, decimal weightKg, decimal proteinPerKg, decimal fatPct)
    {
        var protein = Math.Round(proteinPerKg * weightKg);
        // Yağ: kalorinin %'si, ancak hormonal sağlık için en az 0.6 g/kg
        var fat = Math.Round(Math.Max(fatPct * kcal / 9m, 0.6m * weightKg));
        var carbs = Math.Round(Math.Max(0m, (kcal - 4m * protein - 9m * fat) / 4m));
        return new MacroTargets(kcal, protein, carbs, fat);
    }
}
