using System.Globalization;
using System.Text;
using FitTrack.Application.DTOs;

namespace FitTrack.Infrastructure.Services;

/// <summary>
/// Türkçe karakter duyarsız (ı/i, ş/s, ğ/g, ü/u, ö/o, ç/c) ve yazım hatası toleranslı (Damerau-Levenshtein)
/// yerel Türk yemekleri &amp; popüler market ürünleri kataloğu. Open Food Facts ile hibrit çalışır.
/// </summary>
public static class TurkishFoodCatalog
{
    private static FoodProductDto P(string name, string? brand, decimal kcal, decimal p, decimal c, decimal f, string? barcode = null)
        => new(barcode, name, brand, kcal, p, c, f, null, true);

    public static readonly IReadOnlyList<FoodProductDto> Items =
    [
        // Popüler Türkiye Market Ürünleri
        P("Filiz Fırın Makarna", "Filiz", 358m, 11.5m, 71.7m, 2.0m, "8690579140010"),
        P("Filiz Burgu Makarna", "Filiz", 356m, 11.0m, 72.0m, 1.5m, "8690579060936"),
        P("Filiz Tam Buğday Makarna", "Filiz", 340m, 13.0m, 64.0m, 2.5m),
        P("Barilla Spagetti Makarna", "Barilla", 359m, 12.5m, 71.2m, 2.0m, "8690579140607"),
        P("Nuh'un Ankara Kepekli Makarna", "Nuh'un Ankara", 353m, 12.5m, 67.6m, 2.1m, "8690576423000"),
        P("Pınar Yarım Yağlı Süt", "Pınar", 47m, 3.1m, 4.7m, 1.5m, "8690565029251"),
        P("Pınar Light Süt", "Pınar", 33m, 3.1m, 5.0m, 0.1m, "8690565151563"),
        P("Pınar Protein Süt", "Pınar", 56m, 10.0m, 4.0m, 0.2m),
        P("Pınar Süzme Peynir", "Pınar", 223m, 13.0m, 3.8m, 17.0m),
        P("Pınar Labne", "Pınar", 200m, 5.5m, 4.5m, 18.0m),
        P("Sütaş Kaymaksız Yoğurt", "Sütaş", 58m, 4.0m, 5.5m, 2.0m),
        P("Sütaş Süzme Yoğurt", "Sütaş", 127m, 8.0m, 5.2m, 8.0m),
        P("Sütaş Ayran", "Sütaş", 37m, 2.0m, 2.7m, 2.0m),
        P("İçim Sade Kefir", "İçim", 48m, 3.1m, 4.0m, 2.0m),
        P("Eti Lifalif Yulaf Ezmesi", "Eti", 365m, 12.6m, 60.7m, 7.0m),
        P("Eti Form Kepekli Bisküvi", "Eti", 384m, 10.5m, 65.0m, 6.8m),
        P("Eti Cicibebe Bisküvi", "Eti", 436m, 7.1m, 74.0m, 12.2m),
        P("Eti Browni Intense Fındıklı", "Eti", 458m, 6.8m, 50.0m, 27.0m, "8690526829487"),
        P("Ülker Çikolatalı Gofret", "Ülker", 535m, 6.3m, 59.0m, 30.0m),
        P("Ülker Bitter Çikolata (%60)", "Ülker", 545m, 7.5m, 46.0m, 36.0m),
        P("Ülker Antep Fıstıklı Çikolata", "Ülker", 548m, 10.0m, 52.0m, 33.2m, "8690504157649"),
        P("Torku Banada Kakaolu Fındık Kreması", "Torku", 538m, 6.5m, 57.0m, 31.0m),
        P("Dardanel Ton Balığı Light (Suda)", "Dardanel", 105m, 24.0m, 0.0m, 0.8m),
        P("Dardanel Ton Balığı (Zeytinyağlı)", "Dardanel", 195m, 24.0m, 0.0m, 11.0m),
        P("Yayla Haşlanmış Nohut", "Yayla", 135m, 7.8m, 20.0m, 2.4m),

        // Yaygın Türk Yemekleri & Temel Besinler
        P("Haşlanmış Yumurta", "Temel Besin", 155m, 12.6m, 1.1m, 10.6m),
        P("Sahanda Yumurta (Tereyağlı)", "Ev Yemeği", 196m, 13.0m, 0.8m, 15.3m),
        P("Menemen", "Ev Yemeği", 118m, 6.2m, 5.4m, 8.0m),
        P("Mercimek Çorbası", "Ev Yemeği", 62m, 3.4m, 9.0m, 1.4m),
        P("Ezogelin Çorbası", "Ev Yemeği", 68m, 3.1m, 10.5m, 1.5m),
        P("Tavuk Suyu Çorba", "Ev Yemeği", 48m, 3.5m, 5.2m, 1.3m),
        P("Izgara Tavuk Göğsü (Pişmiş)", "Temel Besin", 165m, 31.0m, 0.0m, 3.6m),
        P("Izgara Tavuk But / Kalça (Pişmiş)", "Temel Besin", 209m, 26.0m, 0.0m, 10.9m),
        P("Tavuk Sote", "Ev Yemeği", 135m, 18.5m, 4.2m, 4.8m),
        P("Tavuk Döner (Porsiyon)", "Türk Mutfağı", 185m, 25.0m, 2.0m, 8.5m),
        P("Et Döner (Porsiyon)", "Türk Mutfağı", 235m, 24.0m, 1.8m, 14.5m),
        P("Izgara Köfte", "Türk Mutfağı", 242m, 21.0m, 5.0m, 15.2m),
        P("Az Yağlı Dana Kıyma (Pişmiş)", "Temel Besin", 212m, 26.5m, 0.0m, 11.2m),
        P("Izgara Somon Balığı", "Temel Besin", 208m, 20.4m, 0.0m, 13.4m),
        P("Lahmacun", "Türk Mutfağı", 225m, 10.5m, 28.0m, 7.8m),
        P("Kıymalı Pide", "Türk Mutfağı", 255m, 11.5m, 31.0m, 9.2m),
        P("Pirinç Pilavı (Pişmiş)", "Ev Yemeği", 152m, 2.7m, 28.5m, 3.1m),
        P("Bulgur Pilavı (Pişmiş)", "Ev Yemeği", 128m, 3.6m, 23.0m, 2.4m),
        P("Haşlanmış Sade Makarna (Pişmiş)", "Ev Yemeği", 157m, 5.8m, 30.9m, 0.9m),
        P("Kuru Fasulye Yemeği", "Ev Yemeği", 118m, 6.8m, 16.5m, 2.8m),
        P("Nohut Yemeği", "Ev Yemeği", 132m, 7.0m, 18.2m, 3.5m),
        P("Yeşil Mercimek Yemeği", "Ev Yemeği", 112m, 7.6m, 16.8m, 1.6m),
        P("Zeytinyağlı Yaprak Sarma", "Ev Yemeği", 148m, 2.6m, 21.5m, 5.8m),
        P("Karnıyarık", "Ev Yemeği", 142m, 7.5m, 7.2m, 9.4m),
        P("Mantı (Yoğurtlu)", "Türk Mutfağı", 195m, 8.5m, 29.0m, 5.0m),
        P("Çoban Salata", "Salata", 52m, 1.1m, 4.8m, 3.2m),
        P("Cacık", "Ev Yemeği", 46m, 2.5m, 3.4m, 2.4m),
        P("Tam Yağlı Beyaz Peynir", "Temel Besin", 265m, 17.0m, 2.5m, 21.0m),
        P("Lor Peyniri", "Temel Besin", 98m, 14.0m, 3.2m, 3.0m),
        P("Kaşar Peyniri", "Temel Besin", 355m, 25.0m, 1.8m, 27.5m),
        P("Siyah Zeytin", "Temel Besin", 295m, 1.8m, 6.0m, 29.0m),
        P("Tam Buğday Ekmeği", "Fırın", 247m, 10.5m, 43.0m, 3.2m),
        P("Beyaz Ekmek", "Fırın", 265m, 8.8m, 51.0m, 1.8m),
        P("Simit", "Fırın", 315m, 10.2m, 56.0m, 5.6m),
        P("Muz", "Meyve", 89m, 1.1m, 22.8m, 0.3m),
        P("Elma", "Meyve", 52m, 0.3m, 13.8m, 0.2m),
        P("Çiğ Badem", "Kuruyemiş", 579m, 21.2m, 21.6m, 49.9m),
        P("Ceviz İçi", "Kuruyemiş", 654m, 15.2m, 13.7m, 65.2m),
        P("Şekersiz Fıstık Ezmesi", "Temel Besin", 588m, 25.8m, 16.1m, 50.4m),
        P("Whey Protein Tozu", "Takviye", 390m, 78.0m, 7.0m, 5.5m)
    ];

    private static readonly string[] KnownDictionaryWords = Items
        .SelectMany(i => SplitWords(Fold($"{i.Brand} {i.Name}")))
        .Where(w => w.Length >= 4)
        .Distinct()
        .ToArray();

    public static List<FoodProductDto> SearchLocal(string query, int limit = 12)
    {
        var qTokens = SplitWords(Fold(query));
        if (qTokens.Count == 0) return [];

        return Items
            .Select(item => (Item: item, Score: ScoreProduct(item, qTokens)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(limit)
            .Select(x => x.Item)
            .ToList();
    }

    /// <summary>
    /// Kullanıcının "fılız", "fliz", "makrna" gibi Türkçe karakter veya harf hatası içeren sorgusunu
    /// Open Food Facts araması için düzeltilmiş ASCII/bilinen kelime biçimine çevirir.
    /// </summary>
    public static string NormalizeForExternalSearch(string query)
    {
        var tokens = SplitWords(Fold(query));
        if (tokens.Count == 0) return query.Trim();

        var corrected = tokens.Select(t =>
        {
            if (t.Length < 4 || KnownDictionaryWords.Contains(t)) return t;
            var maxDist = t.Length >= 7 ? 2 : 1;
            var best = KnownDictionaryWords
                .Select(w => (Word: w, Dist: EditDistance(t, w)))
                .Where(x => x.Dist <= maxDist)
                .OrderBy(x => x.Dist)
                .ThenBy(x => Math.Abs(x.Word.Length - t.Length))
                .FirstOrDefault();
            return best.Word ?? t;
        });

        return string.Join(' ', corrected);
    }

    public static int ScoreProduct(FoodProductDto p, IReadOnlyList<string> qTokens)
    {
        if (qTokens.Count == 0) return 0;
        var candidateWords = SplitWords(Fold($"{p.Brand} {p.Name}"));
        if (candidateWords.Count == 0) return 0;

        var total = 0;
        var matchedCount = 0;

        foreach (var qt in qTokens)
        {
            var best = 0;
            foreach (var cw in candidateWords)
            {
                if (cw == qt) { best = Math.Max(best, 120); break; }
                if (cw.StartsWith(qt, StringComparison.Ordinal)) { best = Math.Max(best, 100); continue; }
                if (qt.Length >= 3 && cw.Contains(qt, StringComparison.Ordinal)) { best = Math.Max(best, 70); continue; }

                if (qt.Length >= 4 && cw.Length >= 3)
                {
                    var maxDist = qt.Length >= 7 ? 2 : 1;
                    var distFull = EditDistance(qt, cw);
                    if (distFull <= maxDist)
                    {
                        best = Math.Max(best, 82 - distFull * 10);
                        continue;
                    }
                    if (cw.Length > qt.Length)
                    {
                        var distPrefix = EditDistance(qt, cw[..qt.Length]);
                        if (distPrefix <= 1) best = Math.Max(best, 72);
                    }
                }
            }

            if (best > 0)
            {
                matchedCount++;
                total += best;
            }
        }

        if (matchedCount == 0) return 0;
        // Sorgudaki tüm kelimeleri karşılayan sonuçlara bonus ver
        if (matchedCount == qTokens.Count) total += 50;
        if (p.IsTurkishProduct) total += 15;
        return total;
    }

    public static List<string> SplitWords(string folded) =>
        folded.Split([' ', ',', '-', '/', '(', ')', '\'', '"', '.'], StringSplitOptions.RemoveEmptyEntries)
              .Where(t => t.Length >= 2)
              .Distinct()
              .ToList();

    /// <summary>Küçük harf + Türkçe karakter ve aksan sadeleştirme (ı/İ->i, ş->s, ğ->g, ü->u, ö->o, ç->c).</summary>
    public static string Fold(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(ch switch
            {
                'ı' or 'İ' => 'i',
                'ş' or 'Ş' => 's',
                'ğ' or 'Ğ' => 'g',
                'ç' or 'Ç' => 'c',
                'ö' or 'Ö' => 'o',
                'ü' or 'Ü' => 'u',
                _ => char.ToLowerInvariant(ch)
            });
        }
        return sb.ToString();
    }

    /// <summary>Damerau-Levenshtein mesafesi (komşu harf yer değiştirmesi + ekleme/silme/değiştirme).</summary>
    public static int EditDistance(string a, string b)
    {
        int n = a.Length, m = b.Length;
        if (Math.Abs(n - m) > 3) return 99;
        var d = new int[n + 1, m + 1];
        for (var i = 0; i <= n; i++) d[i, 0] = i;
        for (var j = 0; j <= m; j++) d[0, j] = j;

        for (var i = 1; i <= n; i++)
        {
            for (var j = 1; j <= m; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);

                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
        }
        return d[n, m];
    }
}
