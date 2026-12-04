using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FitTrack.Application.Workout;
using FitTrack.Core.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitTrack.Infrastructure.Services;

public class GeminiSettings
{
    public const string SectionName = "Gemini";
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gemini-3.6-flash";
    public string[] FallbackModels { get; set; } = ["gemini-3.5-flash", "gemini-3.5-flash-lite"];
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey) && !ApiKey.StartsWith('<');

    /// <summary>Önce birincil model (gemini-3.6-flash), 503/429/404 veya zaman aşımında yedek ücretsiz modeller sırayla denenir.</summary>
    public IEnumerable<string> ModelsToTry() =>
        new[] { Model }.Concat(FallbackModels ?? Array.Empty<string>())
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>Thinking destekli modellerde thought parçalarını atlayıp gerçek JSON metnini alır.</summary>
    public static string? ExtractResponseText(JsonNode? root)
    {
        var parts = root?["candidates"]?[0]?["content"]?["parts"]?.AsArray();
        if (parts is null || parts.Count == 0) return null;
        var answerPart = parts.LastOrDefault(p => p?["thought"]?.GetValue<bool>() != true) ?? parts.Last();
        return answerPart?["text"]?.GetValue<string>();
    }
}

/// <summary>
/// Gemini (Google AI Studio ücretsiz katman) ile, C#'ta belirlenen iskeletin slotlarına wger adaylarından
/// egzersiz seçtirir. Sadece verilen aday ID'leri kabul edilir; set/tekrar/dinlenme LLM'e bırakılmaz.
/// </summary>
public class GeminiExerciseSelector(HttpClient http, IOptions<GeminiSettings> options, ILogger<GeminiExerciseSelector> logger)
    : IExerciseSelector
{
    private readonly GeminiSettings _s = options.Value;

    public async Task<IReadOnlyList<SlotSelection>?> SelectAsync(
        WorkoutSkeleton skeleton,
        IReadOnlyDictionary<int, IReadOnlyList<ExerciseCandidate>> candidates,
        FitnessGoal goal, Gender gender, CancellationToken ct = default)
    {
        if (!_s.IsConfigured)
        {
            logger.LogInformation("Gemini API anahtarı tanımlı değil; kural tabanlı seçim kullanılacak.");
            return null;
        }

        var body = BuildRequest(skeleton, candidates, goal, gender);
        var payload = body.ToJsonString();

        foreach (var model in _s.ModelsToTry())
        {
            var url = $"{_s.BaseUrl.TrimEnd('/')}/models/{model}:generateContent";
            using var modelCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            modelCts.CancelAfter(TimeSpan.FromSeconds(22));
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
                req.Headers.Add("x-goog-api-key", _s.ApiKey);

                using var resp = await http.SendAsync(req, modelCts.Token);
                if (!resp.IsSuccessStatusCode)
                {
                    logger.LogWarning("Gemini ({Model}) {Status}: {Body}", model, (int)resp.StatusCode, await resp.Content.ReadAsStringAsync(ct));
                    if (resp.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable or HttpStatusCode.NotFound)
                        continue;
                    return null;
                }

                var root = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct));
                var text = GeminiSettings.ExtractResponseText(root);
                if (string.IsNullOrWhiteSpace(text)) continue;
                logger.LogInformation("Antrenman seçimi Gemini ({Model}) ile tamamlandı.", model);
                return Parse(text);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                logger.LogWarning(ex, "Gemini ({Model}) çağrısı başarısız.", model);
                if (ct.IsCancellationRequested) return null;
            }
        }
        return null;
    }

    private static IReadOnlyList<SlotSelection>? Parse(string json)
    {
        var node = JsonNode.Parse(json);
        var arr = node?["selections"]?.AsArray();
        if (arr is null) return null;

        var result = new List<SlotSelection>();
        foreach (var item in arr)
        {
            var day = item?["day"]?.GetValue<int>();
            var slot = item?["slot"]?.GetValue<int>();
            var id = item?["exerciseId"]?.GetValue<int>();
            if (day is null || slot is null || id is null) continue;
            result.Add(new SlotSelection(day.Value - 1, slot.Value - 1, id, "", item?["cue"]?.GetValue<string>()));
        }
        return result;
    }

    private JsonObject BuildRequest(WorkoutSkeleton sk, IReadOnlyDictionary<int, IReadOnlyList<ExerciseCandidate>> cand,
        FitnessGoal goal, Gender gender)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are an evidence-based strength & conditioning coach. A program skeleton (split, sets, reps, rest) has ALREADY been decided by rules; do NOT change it.");
        sb.AppendLine("Your only job: for every day/slot pick ONE exercise from the candidate list of that slot's wger category.");
        sb.AppendLine($"Trainee goal: {goal}; gender: {gender}.");
        sb.AppendLine();
        sb.AppendLine("RULES:");
        sb.AppendLine("- exerciseId MUST be an id from the candidates of the slot's category. Never invent ids.");
        sb.AppendLine("- Prefer mainstream gym exercises (barbell, dumbbell, cable, machine, bodyweight) with good stimulus-to-fatigue ratio. Avoid obscure, unsafe or duplicate-variant exercises.");
        sb.AppendLine("- Compound slots: big multi-joint lifts. Isolation slots: single-joint movements for the named muscle.");
        sb.AppendLine("- Within one day never repeat an exercise. If the same slot appears on several days, use different variations to add variety.");
        sb.AppendLine("- cue: one short, natural Turkish technique tip (max 12 words). Keep exercise names in their original English form; do NOT translate exercise names.");
        sb.AppendLine();
        sb.AppendLine("SKELETON (day numbers and slot numbers are 1-based):");
        foreach (var d in sk.Days)
        {
            sb.AppendLine($"Day {d.DayIndex + 1} - {d.Title}:");
            for (var i = 0; i < d.Slots.Count; i++)
            {
                var p = d.Slots[i];
                sb.AppendLine($"  slot {i + 1}: {p.Slot.Label} | category {p.Slot.WgerCategoryId} | {(p.Slot.IsCompound ? "compound" : "isolation")} | {p.Sets}x{p.RepsMin}-{p.RepsMax}");
            }
        }
        sb.AppendLine();
        sb.AppendLine("CANDIDATES (id:name [equipment]) per wger category id:");
        foreach (var (cat, list) in cand)
        {
            sb.AppendLine($"Category {cat}:");
            sb.AppendLine(string.Join("; ", list.Take(150).Select(c =>
                $"{c.Id}:{c.Name}" + (c.Equipment.Count > 0 ? $" [{string.Join("/", c.Equipment)}]" : ""))));
        }

        var schema = new JsonObject
        {
            ["type"] = "OBJECT",
            ["properties"] = new JsonObject
            {
                ["selections"] = new JsonObject
                {
                    ["type"] = "ARRAY",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "OBJECT",
                        ["properties"] = new JsonObject
                        {
                            ["day"] = new JsonObject { ["type"] = "INTEGER" },
                            ["slot"] = new JsonObject { ["type"] = "INTEGER" },
                            ["exerciseId"] = new JsonObject { ["type"] = "INTEGER" },
                            ["cue"] = new JsonObject { ["type"] = "STRING" }
                        },
                        ["required"] = new JsonArray("day", "slot", "exerciseId", "cue")
                    }
                }
            },
            ["required"] = new JsonArray("selections")
        };

        return new JsonObject
        {
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = sb.ToString() })
            }),
            ["generationConfig"] = new JsonObject
            {
                ["temperature"] = 0.4,
                ["maxOutputTokens"] = 8192,
                ["responseMimeType"] = "application/json",
                ["responseSchema"] = schema
            }
        };
    }
}

