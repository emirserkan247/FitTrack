using System.ComponentModel.DataAnnotations;
using FitTrack.Core.Enums;

namespace FitTrack.Application.DTOs;

public record MacroValues(decimal Calories, decimal ProteinG, decimal CarbsG, decimal FatG)
{
    public static readonly MacroValues Zero = new(0, 0, 0, 0);
    public static MacroValues operator +(MacroValues a, MacroValues b) =>
        new(a.Calories + b.Calories, a.ProteinG + b.ProteinG, a.CarbsG + b.CarbsG, a.FatG + b.FatG);
}

/// <summary>Besin veritabanındaki bir ürün; tüm değerler 100 g başınadır.</summary>
public record FoodProductDto(
    string? Barcode, string Name, string? Brand,
    decimal CaloriesPer100g, decimal ProteinPer100g, decimal CarbsPer100g, decimal FatPer100g,
    string? ImageUrl, bool IsTurkishProduct);

public record FoodSearchResponse(string Query, int Page, int Total, IReadOnlyList<FoodProductDto> Items);

public record AddProductLogRequest(
    [Required, MinLength(6), MaxLength(30)] string Barcode,
    [Range(1, 5000)] decimal Grams,
    MealType? MealType,
    DateOnly? Date);

/// <summary>Elle ekleme: değerler 100 g başınadır, sunucu gramaja göre oranlar.</summary>
public record AddManualLogRequest(
    [Required, MaxLength(250)] string FoodName,
    [MaxLength(150)] string? Brand,
    [Range(1, 5000)] decimal Grams,
    [Range(0, 900)] decimal CaloriesPer100g,
    [Range(0, 100)] decimal ProteinPer100g,
    [Range(0, 100)] decimal CarbsPer100g,
    [Range(0, 100)] decimal FatPer100g,
    MealType? MealType,
    DateOnly? Date);

public record FoodLogEntryDto(
    Guid Id, DateOnly Date, MealType MealType, MealSource Source, string FoodName, string? Brand, string? Barcode,
    decimal Grams, decimal Calories, decimal ProteinG, decimal CarbsG, decimal FatG);

public record MealTotalsDto(MealType MealType, int ItemCount, MacroValues Totals);

/// <summary>Bir günün kaydı: öğeler, toplamlar ve günlük hedefle kıyas.</summary>
public record DailyNutritionLogResponse(
    DateOnly Date,
    IReadOnlyList<FoodLogEntryDto> Entries,
    MacroValues Totals,
    MacroValues? Targets,
    MacroValues? Remaining,
    MacroValues? PercentOfTarget,
    IReadOnlyList<MealTotalsDto> ByMeal);

public record DailySummaryItem(DateOnly Date, int EntryCount, MacroValues Totals, decimal? TargetCalories, decimal? CaloriesPercent);

public record DetectedFoodItem(string Name, decimal EstimatedGrams, decimal Calories, decimal ProteinG, decimal CarbsG, decimal FatG, decimal Confidence);

public record PhotoAnalysisResult(IReadOnlyList<DetectedFoodItem> Items, string? Notes);

public record PhotoAnalysisResponse(
    IReadOnlyList<DetectedFoodItem> Items,
    MacroValues Total,
    string? Notes,
    bool Saved,
    IReadOnlyList<FoodLogEntryDto> Entries);

public record ConfirmPhotoItem(
    [Required, MaxLength(250)] string Name,
    [Range(1, 5000)] decimal Grams,
    [Range(0, 5000)] decimal Calories,
    [Range(0, 500)] decimal ProteinG,
    [Range(0, 500)] decimal CarbsG,
    [Range(0, 500)] decimal FatG);

/// <summary>Önizlenen (Save=false) fotoğraf analiz sonuçlarını yeniden AI çağrısı yapmadan günlüğe kaydeder.</summary>
public record ConfirmPhotoLogRequest(
    [Required, MinLength(1)] IReadOnlyList<ConfirmPhotoItem> Items,
    MealType? MealType,
    DateOnly? Date);
