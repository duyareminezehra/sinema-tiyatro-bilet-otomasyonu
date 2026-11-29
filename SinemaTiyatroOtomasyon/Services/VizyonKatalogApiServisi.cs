using System.Net.Http;
using System.Text.Json;
using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Services;

/// <summary>
/// Apple iTunes Türkiye Sinema Katalog API'sini (ücretsiz ve API anahtarsız) kullanarak
/// internetten canlı film bilgilerini (Başlık, Yönetmen, Süre, Tür, Yaş Sınırı, Konu Özeti) çeken servis.
/// </summary>
public class VizyonKatalogApiServisi : IVizyonKatalogServisi
{
    private static readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    static VizyonKatalogApiServisi()
    {
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("SinemaTiyatroOtomasyon/1.0");
    }

    /// <summary>
    /// Girilen arama terimine göre Türkiye sinema kataloğundan gerçek film verilerini canlı çeker.
    /// </summary>
    public async Task<List<SinemaFilmi>> InternettenFilmAraAsync(string aramaTerimi)
    {
        string sorgu = string.IsNullOrWhiteSpace(aramaTerimi) ? "2024" : aramaTerimi.Trim();
        string encoded = Uri.EscapeDataString(sorgu);
        string url = $"https://itunes.apple.com/search?term={encoded}&country=tr&media=movie&entity=movie&limit=10&lang=tr_tr";

        using var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);

        var filmler = new List<SinemaFilmi>();
        if (!doc.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
            return filmler;

        foreach (var item in results.EnumerateArray())
        {
            string? baslik = item.TryGetProperty("trackName", out var tn) ? tn.GetString() : null;
            if (string.IsNullOrWhiteSpace(baslik))
                continue;

            string yonetmen = item.TryGetProperty("artistName", out var an) && !string.IsNullOrWhiteSpace(an.GetString())
                ? an.GetString()!
                : "Bilinmiyor";

            string tur = item.TryGetProperty("primaryGenreName", out var gn) && !string.IsNullOrWhiteSpace(gn.GetString())
                ? gn.GetString()!
                : "Sinema";

            // Milisaniyeden gerçek dakika süresini hesapla
            int sureDakika = 120;
            if (item.TryGetProperty("trackTimeMillis", out var ttm) && ttm.TryGetInt64(out long millis) && millis > 0)
            {
                int hesaplanan = (int)Math.Round(millis / 60000.0);
                sureDakika = Math.Clamp(hesaplanan, 45, 360);
            }

            // Yaş sınırını içerik derecelendirmesinden çözümle
            string rating = item.TryGetProperty("contentAdvisoryRating", out var car) ? (car.GetString() ?? "") : "";
            int yasSiniri = rating switch
            {
                var r when r.Contains("18") || r.Contains("R") => 18,
                var r when r.Contains("15") || r.Contains("16") => 15,
                var r when r.Contains("13") || r.Contains("PG-13") => 13,
                var r when r.Contains("7") || r.Contains("PG") => 7,
                _ => 0
            };

            string aciklama = string.Empty;
            if (item.TryGetProperty("longDescription", out var ld) && !string.IsNullOrWhiteSpace(ld.GetString()))
                aciklama = ld.GetString()!;
            else if (item.TryGetProperty("shortDescription", out var sd) && !string.IsNullOrWhiteSpace(sd.GetString()))
                aciklama = sd.GetString()!;
            else
                aciklama = $"{baslik} ({yonetmen} tarafından yönetilen {tur} türünde sinema filmi).";

            // Bilim Kurgu, Aksiyon veya Animasyon filmlerinde 3D seçeneğini otomatik işaretle
            bool format3D = tur.Contains("Bilim", StringComparison.OrdinalIgnoreCase) ||
                            tur.Contains("Sci-Fi", StringComparison.OrdinalIgnoreCase) ||
                            tur.Contains("Aksiyon", StringComparison.OrdinalIgnoreCase) ||
                            tur.Contains("Action", StringComparison.OrdinalIgnoreCase) ||
                            tur.Contains("Animasyon", StringComparison.OrdinalIgnoreCase);

            decimal tabanFiyat = format3D ? 195m : 175m;

            filmler.Add(new SinemaFilmi
            {
                Baslik = baslik,
                Yonetmen = yonetmen,
                Tur = tur,
                SureDakika = sureDakika,
                YasSiniri = yasSiniri,
                TabanFiyat = tabanFiyat,
                Puan = 8.4,
                Format3DMi = format3D,
                AltYaziliMi = true,
                Aciklama = aciklama.Length > 450 ? aciklama[..447] + "..." : aciklama
            });
        }

        return filmler;
    }

    /// <summary>
    /// Türkiye'de popüler güncel vizyon aramalarını internetten çekip veritabanına ve seanslara otomatik ekler.
    /// </summary>
    public async Task<List<SinemaFilmi>> GuncelVizyonPaketiniCekAsync()
    {
        string[] populerSorgular = { "Gladiator II", "Venom", "Wild Robot", "Atatürk 1881", "Deadpool" };
        var toplananlar = new List<SinemaFilmi>();

        foreach (string sorgu in populerSorgular)
        {
            var sonuc = await InternettenFilmAraAsync(sorgu);
            var ilk = sonuc.FirstOrDefault();
            if (ilk != null && !toplananlar.Any(x => string.Equals(x.Baslik, ilk.Baslik, StringComparison.OrdinalIgnoreCase)))
            {
                toplananlar.Add(ilk);
            }
        }

        return toplananlar;
    }
}
