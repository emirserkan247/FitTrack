using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using FitTrack.Application.Abstractions;
using FitTrack.Application.DTOs;
using FitTrack.Application.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitTrack.Infrastructure.Services;

/// <summary>
/// Fotoğraftan kalori: Gemini Vision (Google AI Studio ücretsiz katman, kart gerektirmez).
/// Yapılandırılmış JSON şemasıyla öğe öğe tahmini gramaj, kalori ve makro alır.
/// </summary>
public class GeminiFoodPhotoAnalyzer(HttpClient http, IOptions<GeminiSettings> options, ILogger<GeminiFoodPhotoAnalyzer> logger)
    : IFoodPhotoAnalyzer
{
    private readonly GeminiSettings _s = options.Value;

    private const string Prompt = """
        You are an expert sports nutritionist analysing a photo of a meal (Turkish and international cuisine).
        1. Identify every distinct food or drink item visible. Ignore plates, cutlery and packaging.
        2. Estimate the edible portion weight of each item in grams using visual cues (plate size ~26 cm, cutlery, hands, typical serving sizes). Count cooked weight for cooked foods.
        3. For THAT estimated portion compute calories (kcal), protein, carbohydrates and fat in grams. Be realistic and consistent: calories ≈ 4*protein + 4*carbs + 9*fat.
        4. Names must be short and in Turkish (e.g. "Izgara tavuk göğsü", "Pilav", "Çoban salata").
        5. confidence is 0-1 (how sure you are about identification and portion).
        6. If there is no food in the photo, return an empty items array and explain in notes.
        notes: one short Turkish sentence about assumptions (e.g. hidden oil, sauces).
        """;

    public async Task<PhotoAnalysisResult> AnalyzeAsync(byte[] image, string mimeType, CancellationToken ct = default)
    {
        if (!_s.IsConfigured)
            throw new ExternalServiceException("Gemini API anahtarı tanımlı değil (Gemini:ApiKey). Ücretsiz anahtar: https://aistudio.google.com/apikey");

        var body = new JsonObject
        {
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(
                    new JsonObject { ["text"] = Prompt },
                    new JsonObject { ["inline_data"] = new JsonObject { ["mime_type"] = mimeType, ["data"] = Convert.ToBase64String(image) } })
            }),
            ["generationConfig"] = new JsonObject
            {
                ["temperature"] = 0.2,
                ["maxOutputTokens"] = 4096,
                ["responseMimeType"] = "application/json",
                ["responseSchema"] = Schema()
            }
        };

        var payload = body.ToJsonString();
        HttpStatusCode? lastStatus = null;

        foreach (var model in _s.ModelsToTry())
        {
            var url = $"{_s.BaseUrl.TrimEnd('/')}/models/{model}:generateContent";
            using var modelCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            modelCts.CancelAfter(TimeSpan.FromSeconds(14));
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                req.Headers.Add("x-goog-api-key", _s.ApiKey);

                using var resp = await http.SendAsync(req, modelCts.Token);
                var raw = await resp.Content.ReadAsStringAsync(ct);
                if (!resp.IsSuccessStatusCode)
                {
                    lastStatus = resp.StatusCode;
                    logger.LogWarning("Gemini Vision ({Model}) {Status}: {Body}", model, (int)resp.StatusCode, raw);
                    if (resp.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable or HttpStatusCode.NotFound)
                        continue;
                    throw new ExternalServiceException("Fotoğraf analiz servisi (Gemini) şu an yanıt vermiyor.");
                }

                var text = GeminiSettings.ExtractResponseText(JsonNode.Parse(raw));
                if (string.IsNullOrWhiteSpace(text))
                    throw new UnprocessableException("Fotoğraf analiz edilemedi (boş yanıt). Daha net bir fotoğraf deneyin.");

                logger.LogInformation("Yemek fotoğrafı Gemini ({Model}) ile analiz edildi.", model);
                return Parse(text);
            }
            catch (AppException) { throw; }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
            {
                logger.LogWarning(ex, "Gemini Vision ({Model}) çağrısı başarısız.", model);
                if (ct.IsCancellationRequested) break;
            }
        }

        throw new ExternalServiceException(lastStatus == HttpStatusCode.TooManyRequests
            ? "Gemini ücretsiz kullanım kotası doldu, biraz sonra tekrar deneyin."
            : "Fotoğraf analiz servisi (Gemini) şu an yoğun veya ulaşılamıyor, biraz sonra tekrar deneyin.");
    }

    private static PhotoAnalysisResult Parse(string json)
    {
        var node = JsonNode.Parse(json);
        var items = new List<DetectedFoodItem>();

        foreach (var i in node?["items"]?.AsArray() ?? new JsonArray())
        {
            var name = i?["name"]?.GetValue<string>()?.Trim();
            var grams = Dec(i, "estimatedGrams");
            var p = Dec(i, "proteinG"); var c = Dec(i, "carbsG"); var f = Dec(i, "fatG");
            var kcal = Dec(i, "calories");
            if (string.IsNullOrWhiteSpace(name) || grams <= 0 || grams > 3000) continue;

            // Tutarlılık: kalori makrolardan %30'dan fazla sapıyorsa makrolardan türet
            var fromMacros = 4 * p + 4 * c + 9 * f;
            if (fromMacros > 0 && (kcal <= 0 || Math.Abs(kcal - fromMacros) / fromMacros > 0.30m)) kcal = fromMacros;

            items.Add(new DetectedFoodItem(name, Math.Round(grams), Math.Round(kcal, 1), Math.Round(p, 1), Math.Round(c, 1), Math.Round(f, 1),
                Math.Clamp(Math.Round(Dec(i, "confidence"), 2), 0, 1)));
        }

        var notes = node?["notes"]?.GetValue<string>();
        if (items.Count == 0)
            throw new UnprocessableException(string.IsNullOrWhiteSpace(notes) ? "Fotoğrafta yemek tespit edilemedi." : $"Fotoğrafta yemek tespit edilemedi: {notes}");

        return new PhotoAnalysisResult(items, notes);
    }

    private static decimal Dec(JsonNode? n, string prop)
    {
        var v = n?[prop];
        if (v is null) return 0;
        try { return v.GetValue<decimal>(); } catch { try { return (decimal)v.GetValue<double>(); } catch { return 0; } }
    }

    private static JsonObject Schema()
    {
        static JsonObject T(string type) => new() { ["type"] = type };
        return new JsonObject
        {
            ["type"] = "OBJECT",
            ["properties"] = new JsonObject
            {
                ["items"] = new JsonObject
                {
                    ["type"] = "ARRAY",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "OBJECT",
                        ["properties"] = new JsonObject
                        {
                            ["name"] = T("STRING"),
                            ["estimatedGrams"] = T("NUMBER"),
                            ["calories"] = T("NUMBER"),
                            ["proteinG"] = T("NUMBER"),
                            ["carbsG"] = T("NUMBER"),
                            ["fatG"] = T("NUMBER"),
                            ["confidence"] = T("NUMBER")
                        },
                        ["required"] = new JsonArray("name", "estimatedGrams", "calories", "proteinG", "carbsG", "fatG", "confidence")
                    }
                },
                ["notes"] = T("STRING")
            },
            ["required"] = new JsonArray("items", "notes")
        };
    }
}
