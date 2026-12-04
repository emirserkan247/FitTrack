using System.Net.Http.Json;
using System.Text.Json;
using FitTrack.Application.Workout;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FitTrack.Infrastructure.Services;

public class WgerSettings
{
    public const string SectionName = "Wger";
    public string BaseUrl { get; set; } = "https://wger.de/api/v2";
    public string? ApiToken { get; set; }
}

/// <summary>wger açık egzersiz veritabanı (ücretsiz). Kategori başına İngilizce egzersizleri çeker, 24 saat önbellekler.</summary>
public class WgerExerciseCatalog(HttpClient http, IMemoryCache cache, ILogger<WgerExerciseCatalog> logger) : IExerciseCatalog
{
    private const int EnglishLanguageId = 2;

    // wger bazı kayıtlarda İngilizce etiketi altında İspanyolca/Almanca/Portekizce/Fransızca isim tutuyor.
    private static readonly HashSet<string> ForeignWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "con","de","del","al","el","la","los","las","para","sin","mit","und","ohne","der","die","das","avec","sur","du","des",
        "une","com","uma","em","na","per","della","di","agarre","remo","remada","rudern","flexiones","sentadillas","sentadilla",
        "elevaciones","elevacion","mancuernas","barra","pecho","cuerda","polea","inclinado","estocadas","puxada","halteres",
        "supino","jalon","tirage","traction","tracciones","trazioni","rematore","bilanciere","manubri","kniebeuge","bankdruecken","hantel"
    };

    /// <summary>Sadece İngilizce görünen adları kabul eder: ASCII dışı harf yok ve yabancı dil kelimesi yok.</summary>
    internal static bool LooksEnglish(string name)
    {
        if (name.Any(ch => ch > 127 && char.IsLetter(ch))) return false;
        var words = name.Split(new[] { ' ', '-', '/', '(', ')', ',' }, StringSplitOptions.RemoveEmptyEntries);
        return !words.Any(ForeignWords.Contains);
    }

    public async Task<IReadOnlyList<ExerciseCandidate>> GetByCategoryAsync(int wgerCategoryId, CancellationToken ct = default)
    {
        if (cache.TryGetValue(CacheKey(wgerCategoryId), out IReadOnlyList<ExerciseCandidate>? cached) && cached is not null)
            return cached;

        try
        {
            var list = new List<ExerciseCandidate>();
            string? url = $"exerciseinfo/?language={EnglishLanguageId}&category={wgerCategoryId}&limit=100&format=json";

            for (var page = 0; page < 5 && url is not null; page++)
            {
                using var resp = await http.GetAsync(url, ct);
                resp.EnsureSuccessStatusCode();
                using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);

                foreach (var e in doc.RootElement.GetProperty("results").EnumerateArray())
                {
                    var translations = e.GetProperty("translations").EnumerateArray().ToList();
                    string? Pick(int lang) => translations
                        .Where(t => t.GetProperty("language").GetInt32() == lang)
                        .Select(t => t.GetProperty("name").GetString()).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n))?.Trim();

                    var name = Pick(EnglishLanguageId);
                    if (string.IsNullOrWhiteSpace(name) || !LooksEnglish(name)) continue;

                    list.Add(new ExerciseCandidate(
                        e.GetProperty("id").GetInt32(),
                        name.Trim(),
                        e.GetProperty("category").GetProperty("name").GetString() ?? "",
                        e.GetProperty("equipment").EnumerateArray().Select(x => x.GetProperty("name").GetString() ?? "").ToList(),
                        e.GetProperty("muscles").EnumerateArray()
                            .Select(x => x.GetProperty("name_en").GetString() is { Length: > 0 } en ? en : x.GetProperty("name").GetString() ?? "")
                            .ToList()));
                }

                var next = doc.RootElement.GetProperty("next");
                url = next.ValueKind == JsonValueKind.String ? next.GetString() : null;
            }

            IReadOnlyList<ExerciseCandidate> result = list.DistinctBy(x => x.Name.ToLowerInvariant()).OrderBy(x => x.Name).ToList();
            if (result.Count > 0)
                cache.Set(CacheKey(wgerCategoryId), result, TimeSpan.FromHours(24));
            return result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
        {
            logger.LogWarning(ex, "wger kategori {Category} alınamadı; yedek egzersiz listesi kullanılacak.", wgerCategoryId);
            return Array.Empty<ExerciseCandidate>();
        }
    }

    private static string CacheKey(int cat) => $"wger:cat:{cat}";
}

