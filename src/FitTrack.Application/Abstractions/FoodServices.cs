using FitTrack.Application.DTOs;
using FitTrack.Core.Enums;

namespace FitTrack.Application.Abstractions;

public interface IFoodDatabase
{
    /// <summary>Marka/ürün adıyla arama (ör. "Filiz makarna"). Türkiye ürünleri öne alınır.</summary>
    Task<FoodSearchResponse> SearchAsync(string query, int page, int pageSize, CancellationToken ct = default);
    Task<FoodProductDto?> GetByBarcodeAsync(string barcode, CancellationToken ct = default);
}

public interface IFoodPhotoAnalyzer
{
    /// <summary>Yemek fotoğrafını analiz edip öğe öğe tahmini gramaj ve makro döndürür.</summary>
    Task<PhotoAnalysisResult> AnalyzeAsync(byte[] image, string mimeType, CancellationToken ct = default);
}

public interface IFoodLogService
{
    Task<FoodLogEntryDto> AddProductAsync(Guid userId, AddProductLogRequest request, CancellationToken ct = default);
    Task<FoodLogEntryDto> AddManualAsync(Guid userId, AddManualLogRequest request, CancellationToken ct = default);
    Task<PhotoAnalysisResponse> AnalyzePhotoAsync(Guid userId, byte[] image, string mimeType, MealType? mealType, DateOnly? date, bool save, CancellationToken ct = default);
    Task<IReadOnlyList<FoodLogEntryDto>> SavePhotoItemsAsync(Guid userId, ConfirmPhotoLogRequest request, CancellationToken ct = default);
    Task<DailyNutritionLogResponse> GetDayAsync(Guid userId, DateOnly? date, CancellationToken ct = default);
    Task<IReadOnlyList<DailySummaryItem>> GetRangeAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid entryId, CancellationToken ct = default);
}
