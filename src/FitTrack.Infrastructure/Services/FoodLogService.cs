using FitTrack.Application.Abstractions;
using FitTrack.Application.DTOs;
using FitTrack.Application.Exceptions;
using FitTrack.Core.Entities;
using FitTrack.Core.Enums;
using FitTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitTrack.Infrastructure.Services;

public class FoodLogService(AppDbContext db, IFoodDatabase foods, IFoodPhotoAnalyzer photos) : IFoodLogService
{
    private const int MaxRangeDays = 62;

    // Uygulama Türkiye saatine göre çalışır (UTC+3, DST yok)
    private static DateTime LocalNow => DateTime.UtcNow.AddHours(3);
    private static DateOnly Today => DateOnly.FromDateTime(LocalNow);

    private static MealType InferMeal(MealType? given)
    {
        if (given is { } m) return m;
        var h = LocalNow.Hour;
        return h < 11 ? MealType.Breakfast : h < 16 ? MealType.Lunch : h < 21 ? MealType.Dinner : MealType.Snack;
    }

    public async Task<FoodLogEntryDto> AddProductAsync(Guid userId, AddProductLogRequest r, CancellationToken ct = default)
    {
        var product = await foods.GetByBarcodeAsync(r.Barcode, ct)
                      ?? throw new NotFoundException("Bu barkoda ait ürün bulunamadı. Aramadan seçin veya elle ekleyin.");

        var entry = NewEntry(userId, r.Date, r.MealType, MealSource.BrandSearch, product.Name, product.Brand, product.Barcode,
            r.Grams, Scale(product.CaloriesPer100g, product.ProteinPer100g, product.CarbsPer100g, product.FatPer100g, r.Grams));
        db.FoodLogEntries.Add(entry);
        await db.SaveChangesAsync(ct);
        return Map(entry);
    }

    public async Task<FoodLogEntryDto> AddManualAsync(Guid userId, AddManualLogRequest r, CancellationToken ct = default)
    {
        var entry = NewEntry(userId, r.Date, r.MealType, MealSource.Manual, r.FoodName.Trim(), r.Brand?.Trim(), null,
            r.Grams, Scale(r.CaloriesPer100g, r.ProteinPer100g, r.CarbsPer100g, r.FatPer100g, r.Grams));
        db.FoodLogEntries.Add(entry);
        await db.SaveChangesAsync(ct);
        return Map(entry);
    }

    public async Task<PhotoAnalysisResponse> AnalyzePhotoAsync(Guid userId, byte[] image, string mimeType,
        MealType? mealType, DateOnly? date, bool save, CancellationToken ct = default)
    {
        var result = await photos.AnalyzeAsync(image, mimeType, ct);
        var total = result.Items.Aggregate(MacroValues.Zero, (a, i) => a + new MacroValues(i.Calories, i.ProteinG, i.CarbsG, i.FatG));
        total = Round(total);

        var entries = new List<FoodLogEntryDto>();
        if (save)
        {
            var meal = InferMeal(mealType);
            var list = result.Items.Select(i => NewEntry(userId, date, meal, MealSource.PhotoAnalysis, i.Name, null, null,
                i.EstimatedGrams, new MacroValues(i.Calories, i.ProteinG, i.CarbsG, i.FatG))).ToList();
            db.FoodLogEntries.AddRange(list);
            await db.SaveChangesAsync(ct);
            entries = list.Select(Map).ToList();
        }

        return new PhotoAnalysisResponse(result.Items, total, result.Notes, save, entries);
    }

    public async Task<IReadOnlyList<FoodLogEntryDto>> SavePhotoItemsAsync(Guid userId, ConfirmPhotoLogRequest r, CancellationToken ct = default)
    {
        if (r.Items is null || r.Items.Count == 0)
            throw new ValidationAppException("Kaydedilecek en az bir besin öğesi gönderin.");

        var meal = InferMeal(r.MealType);
        var list = r.Items.Select(i => NewEntry(
            userId, r.Date, meal, MealSource.PhotoAnalysis, i.Name.Trim(), null, null,
            Math.Round(i.Grams, 1),
            new MacroValues(Math.Round(i.Calories, 1), Math.Round(i.ProteinG, 1), Math.Round(i.CarbsG, 1), Math.Round(i.FatG, 1)))).ToList();

        db.FoodLogEntries.AddRange(list);
        await db.SaveChangesAsync(ct);
        return list.Select(Map).ToList();
    }

    public async Task<DailyNutritionLogResponse> GetDayAsync(Guid userId, DateOnly? date, CancellationToken ct = default)
    {
        var day = date ?? Today;
        var entries = await db.FoodLogEntries.AsNoTracking()
            .Where(e => e.UserId == userId && e.Date == day)
            .OrderBy(e => e.CreatedAtUtc).ToListAsync(ct);

        var profile = await db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct);

        var totals = Round(Sum(entries));
        MacroValues? targets = null, remaining = null, percent = null;
        if (profile?.TargetCalories is { } kcal)
        {
            targets = new MacroValues(kcal, profile.TargetProteinG ?? 0, profile.TargetCarbsG ?? 0, profile.TargetFatG ?? 0);
            remaining = new MacroValues(targets.Calories - totals.Calories, targets.ProteinG - totals.ProteinG,
                targets.CarbsG - totals.CarbsG, targets.FatG - totals.FatG);
            percent = new MacroValues(Pct(totals.Calories, targets.Calories), Pct(totals.ProteinG, targets.ProteinG),
                Pct(totals.CarbsG, targets.CarbsG), Pct(totals.FatG, targets.FatG));
        }

        var byMeal = entries.GroupBy(e => e.MealType).OrderBy(g => g.Key)
            .Select(g => new MealTotalsDto(g.Key, g.Count(), Round(Sum(g)))).ToList();

        return new DailyNutritionLogResponse(day, entries.Select(Map).ToList(), totals, targets, remaining, percent, byMeal);
    }

    public async Task<IReadOnlyList<DailySummaryItem>> GetRangeAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (to < from) throw new ValidationAppException("'to' tarihi 'from' tarihinden önce olamaz.");
        if (to.DayNumber - from.DayNumber + 1 > MaxRangeDays) throw new ValidationAppException($"En fazla {MaxRangeDays} günlük aralık sorgulanabilir.");

        var entries = await db.FoodLogEntries.AsNoTracking()
            .Where(e => e.UserId == userId && e.Date >= from && e.Date <= to).ToListAsync(ct);
        var targetKcal = await db.UserProfiles.AsNoTracking().Where(p => p.UserId == userId)
            .Select(p => p.TargetCalories).FirstOrDefaultAsync(ct);

        var byDate = entries.GroupBy(e => e.Date).ToDictionary(g => g.Key, g => g.ToList());
        var result = new List<DailySummaryItem>();
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            var list = byDate.GetValueOrDefault(d) ?? new List<FoodLogEntry>();
            var t = Round(Sum(list));
            result.Add(new DailySummaryItem(d, list.Count, t, targetKcal, targetKcal is > 0 ? Pct(t.Calories, targetKcal.Value) : null));
        }
        return result;
    }

    public async Task DeleteAsync(Guid userId, Guid entryId, CancellationToken ct = default)
    {
        var n = await db.FoodLogEntries.Where(e => e.Id == entryId && e.UserId == userId).ExecuteDeleteAsync(ct);
        if (n == 0) throw new NotFoundException("Kayıt bulunamadı.");
    }

    // ---- yardımcılar ----

    private static FoodLogEntry NewEntry(Guid userId, DateOnly? date, MealType? meal, MealSource source, string name,
        string? brand, string? barcode, decimal grams, MacroValues m) => new()
    {
        UserId = userId,
        Date = date ?? Today,
        MealType = InferMeal(meal),
        Source = source,
        FoodName = name.Length > 250 ? name[..250] : name,
        Brand = brand is { Length: > 150 } ? brand[..150] : brand,
        Barcode = barcode,
        Grams = grams,
        Calories = m.Calories,
        ProteinG = m.ProteinG,
        CarbsG = m.CarbsG,
        FatG = m.FatG
    };

    /// <summary>100 g değerlerini girilen gramaja oranlar.</summary>
    internal static MacroValues Scale(decimal kcal100, decimal p100, decimal c100, decimal f100, decimal grams)
    {
        var k = grams / 100m;
        return new MacroValues(Math.Round(kcal100 * k, 1), Math.Round(p100 * k, 1), Math.Round(c100 * k, 1), Math.Round(f100 * k, 1));
    }

    private static MacroValues Sum(IEnumerable<FoodLogEntry> e) =>
        e.Aggregate(MacroValues.Zero, (a, x) => a + new MacroValues(x.Calories, x.ProteinG, x.CarbsG, x.FatG));

    private static MacroValues Round(MacroValues m) =>
        new(Math.Round(m.Calories, 1), Math.Round(m.ProteinG, 1), Math.Round(m.CarbsG, 1), Math.Round(m.FatG, 1));

    private static decimal Pct(decimal value, decimal target) => target <= 0 ? 0 : Math.Round(value / target * 100m, 1);

    private static FoodLogEntryDto Map(FoodLogEntry e) => new(e.Id, e.Date, e.MealType, e.Source, e.FoodName, e.Brand,
        e.Barcode, e.Grams, e.Calories, e.ProteinG, e.CarbsG, e.FatG);
}
