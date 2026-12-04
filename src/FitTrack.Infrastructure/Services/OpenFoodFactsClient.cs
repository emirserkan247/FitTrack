using System.Globalization;
using System.Text.Json;
using FitTrack.Application.Abstractions;
using FitTrack.Application.DTOs;
using FitTrack.Application.Exceptions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FitTrack.Infrastructure.Services;

public class OpenFoodFactsSettings
{
    public const string SectionName = "OpenFoodFacts";
    /// <summary>Open Food Facts'in yeni arama servisi (search-a-licious). Eski search.pl sık sık 503 veriyor.</summary>
    public string SearchBaseUrl { get; set; } = "https://search.openfoodfacts.org";
    public string UserAgent { get; set; } = "FitTrack/1.0";
}

/// <summary>
/// Hibrit besin arama servisi:
/// 1) Türkçe karakter duyarsız ve yazım hatası toleranslı yerel Türk besin/market kataloğu (anında yanıt).
/// 2) Open Food Facts canlı internet araması (yazım düzeltmeli sorgu + Türkiye barkod önceliği).
/// Open Food Facts yavaşlarsa veya erişilemezse yerel sonuçlarla kesintisiz çalışmaya devam eder.
/// </summary>
public class OpenFoodFactsClient(HttpClient http, IMemoryCache cache, ILogger<OpenFoodFactsClient> logger) : IFoodDatabase
{
    private const string Fields = "code,product_name,brands,nutriments,image_front_small_url";

    public async Task<FoodSearchResponse> SearchAsync(string query, int page, int pageSize, CancellationToken ct = default)
    {
        query = query.Trim();
        var normalizedKey = TurkishFoodCatalog.Fold(query);
        var key = $"off:hybrid:{normalizedKey}:{page}:{pageSize}";
        if (cache.TryGetValue(key, out FoodSearchResponse? cached) && cached is not null) return cached;

        var tokens = TurkishFoodCatalog.SplitWords(normalizedKey);
        var localHits = page == 1 ? TurkishFoodCatalog.SearchLocal(query, pageSize) : [];

        // "fılız" -> "filiz", "fliz makrna" -> "filiz makarna" düzeltmesiyle Open Food Facts sorgusu
        var correctedQuery = TurkishFoodCatalog.NormalizeForExternalSearch(query);
        var correctedTokens = TurkishFoodCatalog.SplitWords(TurkishFoodCatalog.Fold(correctedQuery));
        var scoringTokens = tokens.Concat(correctedTokens).Distinct().ToList();

        List<FoodProductDto> remoteHits = [];
        var remoteTotal = 0;

        // 2 karakterlik çok kısa öneklerde ("fi") Open Food Facts tam kelime eşleşmesi beklediğinden
        // düzeltilmiş kelime varsa onu, yoksa doğrudan sorguyu kısa zaman aşımıyla gönder.
        using var remoteCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        remoteCts.CancelAfter(TimeSpan.FromSeconds(4.5));

        try
        {
            var effectiveRemoteQuery = correctedQuery.Length >= 3 ? correctedQuery : query;
            (remoteHits, remoteTotal) = await QueryAsync(effectiveRemoteQuery, page, pageSize, remoteCts.Token, throwOnError: localHits.Count == 0);

            if (remoteHits.Count < 5 && correctedTokens.Count > 1)
            {
                var (more, moreTotal) = await QueryAsync(string.Join(" OR ", correctedTokens), page, pageSize, remoteCts.Token, throwOnError: false);
                remoteHits = remoteHits.Concat(more).ToList();
                remoteTotal = Math.Max(remoteTotal, moreTotal);
            }
        }
        catch (ExternalServiceException) when (localHits.Count > 0)
        {
            // Yerel sonuçlar varken dış servis hatası kullanıcıyı engellemesin
        }

        var combined = localHits
            .Concat(remoteHits)
            .DistinctBy(h => !string.IsNullOrWhiteSpace(h.Barcode)
                ? $"bc:{h.Barcode}"
                : $"nm:{TurkishFoodCatalog.Fold($"{h.Brand}|{h.Name}")}")
            .Select(h => (Item: h, Score: TurkishFoodCatalog.ScoreProduct(h, scoringTokens)))
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Item.IsTurkishProduct)
            .Select(x => x.Item)
            .Take(pageSize)
            .ToList();

        var total = Math.Max(remoteTotal, combined.Count);
        var result = new FoodSearchResponse(query, page, total, combined);
        cache.Set(key, result, TimeSpan.FromMinutes(10));

        // Aramadan dönen barkodları anında önbellekle; kullanıcı "Ekle" dediğinde ikinci HTTP isteği ve 404/503 riski olmasın
        foreach (var item in combined)
        {
            if (string.IsNullOrWhiteSpace(item.Barcode)) continue;
            var digits = new string(item.Barcode.Where(char.IsDigit).ToArray());
            if (digits.Length >= 6)
                cache.Set($"off:barcode:{digits}", item, TimeSpan.FromHours(6));
        }

        return result;
    }

    public async Task<FoodProductDto?> GetByBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        barcode = new string(barcode.Where(char.IsDigit).ToArray());
        if (barcode.Length < 6) return null;

        var localMatch = TurkishFoodCatalog.Items.FirstOrDefault(i => i.Barcode == barcode);

        var key = $"off:barcode:{barcode}";
        if (cache.TryGetValue(key, out FoodProductDto? cached)) return cached;

        var (hits, _) = await QueryAsync($"code:{barcode}", 1, 5, ct, throwOnError: localMatch is null);
        var product = hits.FirstOrDefault(h => h.Barcode == barcode) ?? localMatch;
        if (product is not null) cache.Set(key, product, TimeSpan.FromHours(6));
        return product;
    }

    private async Task<(List<FoodProductDto> Hits, int Total)> QueryAsync(string q, int page, int pageSize, CancellationToken ct, bool throwOnError)
    {
        var url = $"search?q={Uri.EscapeDataString(q)}&page={page}&page_size={pageSize}&fields={Fields}";
        try
        {
            using var resp = await http.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode)
            {
                logger.LogWarning("Open Food Facts {Status} for {Url}", (int)resp.StatusCode, url);
                if (!throwOnError) return ([], 0);
                throw new ExternalServiceException("Besin veritabanı (Open Food Facts) şu an yanıt vermiyor, biraz sonra tekrar deneyin.");
            }

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var list = new List<FoodProductDto>();
            if (doc.RootElement.TryGetProperty("hits", out var hits))
                foreach (var h in hits.EnumerateArray())
                    if (Map(h) is { } p) list.Add(p);

            var total = doc.RootElement.TryGetProperty("count", out var c) && c.TryGetInt32(out var n) ? n : list.Count;
            return (list, total);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(ex, "Open Food Facts isteği başarısız veya zaman aşımı: {Url}", url);
            if (!throwOnError) return ([], 0);
            throw new ExternalServiceException("Besin veritabanı (Open Food Facts) şu an ulaşılamıyor, biraz sonra tekrar deneyin.");
        }
    }

    private static FoodProductDto? Map(JsonElement h)
    {
        var name = ReadText(h, "product_name");
        var brand = ReadText(h, "brands");
        if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(brand)) return null;

        if (!h.TryGetProperty("nutriments", out var n) || n.ValueKind != JsonValueKind.Object) return null;

        decimal? kcal = Num(n, "energy-kcal_100g");
        var protein = Num(n, "proteins_100g");
        var carbs = Num(n, "carbohydrates_100g");
        var fat = Num(n, "fat_100g");
        if (kcal is null && Num(n, "energy_100g") is { } kj) kcal = kj / 4.184m;
        if (kcal is null && protein is null && carbs is null && fat is null) return null;

        var p = Math.Clamp(protein ?? 0, 0m, 100m);
        var c = Math.Clamp(carbs ?? 0, 0m, 100m);
        var f = Math.Clamp(fat ?? 0, 0m, 100m);
        var safeKcal = Math.Clamp(kcal ?? (4 * p + 4 * c + 9 * f), 0m, 900m);

        var rawCode = ReadText(h, "code");
        var code = rawCode is null ? null : new string(rawCode.Where(char.IsDigit).ToArray());
        if (code is { Length: < 6 or > 30 }) code = null;

        var rawImg = ReadText(h, "image_front_small_url");
        var safeImg = rawImg is not null && (rawImg.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || rawImg.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            ? rawImg
            : null;

        var finalName = (string.IsNullOrWhiteSpace(name) ? brand! : name!.Trim());
        if (finalName.Length > 250) finalName = finalName[..250];
        var finalBrand = brand is { Length: > 150 } ? brand[..150] : brand;

        return new FoodProductDto(
            code,
            finalName,
            finalBrand,
            Math.Round(safeKcal, 1), Math.Round(p, 1), Math.Round(c, 1), Math.Round(f, 1),
            safeImg,
            code is not null && (code.StartsWith("868") || code.StartsWith("869")));
    }

    private static decimal? Num(JsonElement n, string prop)
    {
        if (!n.TryGetProperty(prop, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.Number when v.TryGetDecimal(out var d) => d,
            JsonValueKind.Number => (decimal)v.GetDouble(),
            JsonValueKind.String when decimal.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) => d,
            _ => null
        };
    }

    private static string? ReadText(JsonElement h, string prop)
    {
        if (!h.TryGetProperty(prop, out var v)) return null;
        string? s = v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Array => string.Join(", ", v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString())),
            JsonValueKind.Object => PickLang(v),
            _ => null
        };
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = string.Join(", ", s.Split(',').Select(p => StripLangPrefix(p.Trim())).Where(p => p.Length > 0));
        return s.Length == 0 ? null : s;
    }

    private static string? PickLang(JsonElement obj)
    {
        foreach (var lang in new[] { "tr", "main", "en" })
            if (obj.TryGetProperty(lang, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()))
                return v.GetString();
        foreach (var p in obj.EnumerateObject())
            if (p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Value.GetString()))
                return p.Value.GetString();
        return null;
    }

    private static string StripLangPrefix(string s)
        => s.Length > 3 && s[2] == ':' ? s[3..] : s;
}
