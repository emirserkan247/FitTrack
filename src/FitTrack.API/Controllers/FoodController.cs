using FitTrack.API.Security;
using FitTrack.Application.Abstractions;
using FitTrack.Application.DTOs;
using FitTrack.Application.Exceptions;
using FitTrack.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FitTrack.API.Controllers;

public class PhotoUploadRequest
{
    /// <summary>Yemek fotoğrafı (JPEG/PNG/WEBP, en fazla 5 MB).</summary>
    public IFormFile Image { get; set; } = default!;
    /// <summary>Boş bırakılırsa saate göre tahmin edilir.</summary>
    public MealType? MealType { get; set; }
    public DateOnly? Date { get; set; }
    /// <summary>false ise sadece analiz edilir, günlük kayda eklenmez (önizleme).</summary>
    public bool Save { get; set; } = true;
}

[ApiController]
[Authorize]
[Route("api/food")]
public class FoodController(IFoodDatabase foods, IFoodLogService log) : ControllerBase
{
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private Guid UserId => User.GetRequiredUserId();

    /// <summary>Marka/ürün arama (Open Food Facts). Örn: query=Filiz makarna. Değerler 100 g başınadır.</summary>
    [HttpGet("search")]
    public async Task<ActionResult<FoodSearchResponse>> Search(
        [FromQuery] string query, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2)
            throw new ValidationAppException("Arama metni en az 2 karakter olmalı.");
        return Ok(await foods.SearchAsync(query, Math.Max(1, page), Math.Clamp(pageSize, 1, 50), ct));
    }

    [HttpGet("barcode/{barcode}")]
    public async Task<ActionResult<FoodProductDto>> ByBarcode(string barcode, CancellationToken ct)
        => await foods.GetByBarcodeAsync(barcode, ct) is { } p ? Ok(p) : throw new NotFoundException("Ürün bulunamadı.");

    /// <summary>Yemek fotoğrafını Gemini Vision ile analiz eder; öğe başına gramaj/kalori/makro döner ve (Save=true ise) günlük kayda ekler.</summary>
    [HttpPost("analyze-photo")]
    [EnableRateLimiting(RateLimitPolicies.AiPhotoDaily)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxImageBytes + 512 * 1024)]
    public async Task<ActionResult<PhotoAnalysisResponse>> AnalyzePhoto([FromForm] PhotoUploadRequest request, CancellationToken ct)
    {
        var file = request.Image ?? throw new ValidationAppException("'image' alanında bir fotoğraf gönderin.");
        if (file.Length == 0) throw new ValidationAppException("Dosya boş.");
        if (file.Length > MaxImageBytes) throw new ValidationAppException("Fotoğraf en fazla 5 MB olabilir.");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        // İstemcinin Content-Type'ına güvenme; dosya imzasından (magic bytes) türü belirle
        var mime = DetectImageMime(bytes) ?? throw new ValidationAppException("Sadece JPEG, PNG veya WEBP fotoğraf yüklenebilir.");

        return Ok(await log.AnalyzePhotoAsync(UserId, bytes, mime, request.MealType, request.Date, request.Save, ct));
    }

    private static string? DetectImageMime(byte[] b)
    {
        if (b.Length > 12 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
        if (b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "image/webp";
        return null;
    }
}

[ApiController]
[Authorize]
[Route("api/log")]
public class LogController(IFoodLogService log) : ControllerBase
{
    private Guid UserId => User.GetRequiredUserId();

    /// <summary>Günlük kayıt: öğeler, toplam makrolar ve hedefle kıyas (kalan / yüzde). date boşsa bugün.</summary>
    [HttpGet]
    public async Task<ActionResult<DailyNutritionLogResponse>> GetDay([FromQuery] DateOnly? date, CancellationToken ct)
        => Ok(await log.GetDayAsync(UserId, date, ct));

    /// <summary>Tarih aralığı için günlük toplamlar ve hedef yüzdesi (en fazla 62 gün).</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<IReadOnlyList<DailySummaryItem>>> Summary([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
        => Ok(await log.GetRangeAsync(UserId, from, to, ct));

    /// <summary>Aramadan seçilen ürünü barkod + gramajla ekler; sunucu 100 g değerlerini orantılar.</summary>
    [HttpPost("entries/product")]
    public async Task<ActionResult<FoodLogEntryDto>> AddProduct(AddProductLogRequest request, CancellationToken ct)
        => StatusCode(201, await log.AddProductAsync(UserId, request, ct));

    /// <summary>Veritabanında olmayan besin için 100 g değerleriyle elle ekleme.</summary>
    [HttpPost("entries/manual")]
    public async Task<ActionResult<FoodLogEntryDto>> AddManual(AddManualLogRequest request, CancellationToken ct)
        => StatusCode(201, await log.AddManualAsync(UserId, request, ct));

    /// <summary>Fotoğraf önizlemesinden (Save=false) onaylanan öğeleri günlüğe kaydeder.</summary>
    [HttpPost("entries/photo-confirm")]
    public async Task<ActionResult<IReadOnlyList<FoodLogEntryDto>>> ConfirmPhoto(ConfirmPhotoLogRequest request, CancellationToken ct)
        => StatusCode(201, await log.SavePhotoItemsAsync(UserId, request, ct));

    [HttpDelete("entries/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await log.DeleteAsync(UserId, id, ct);
        return NoContent();
    }
}
