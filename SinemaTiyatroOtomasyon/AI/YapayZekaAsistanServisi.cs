using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.AI;

/// <summary>
/// Yönerge Madde 2.5 (Zorunlu Yapay Zeka Desteği) kapsamında geliştirilen Hibrit Yapay Zeka Asistanı.
/// 1) API anahtarı tanımlıysa HttpClient ile Google Gemini API üzerinden canlı doğal dil yanıtı üretir.
/// 2) İnternet veya API anahtarı yoksa yerel Çok Kriterli Skorlama ve Doğal Dil Analiz Motoru ile
///    kullanıcının ruh haline, bütçesine ve tür tercihine göre en uygun Sinema/Tiyatro etkinliğini önerir.
/// </summary>
public class YapayZekaAsistanServisi : IYapayZekaAsistani
{
    private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(12) };

    /// <summary>
    /// Ortam değişkeninden veya .gitignore ile korunan appsettings.secret.json dosyasından API anahtarını okur.
    /// (Yönerge Madde 2.4: API anahtarları kaynak koda gömülmez ve repoya yüklenmez).
    /// </summary>
    public static string? ApiAnahtariOku()
    {
        string? envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(envKey))
            return envKey.Trim();

        string secretPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.secret.json");
        if (File.Exists(secretPath))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(secretPath));
                if (doc.RootElement.TryGetProperty("GeminiApiKey", out var prop))
                {
                    return prop.GetString()?.Trim();
                }
            }
            catch
            {
                // Dosya okunamazsa yerel motora düş
            }
        }
        return null;
    }

    public async Task<string> OneriUretAsync(string kullaniciTercihi, IEnumerable<Etkinlik> etkinlikler)
    {
        var liste = etkinlikler.ToList();
        if (liste.Count == 0)
            return "Veritabanında henüz kayıtlı sinema filmi veya tiyatro oyunu bulunmuyor.";

        string istek = string.IsNullOrWhiteSpace(kullaniciTercihi)
            ? "Bana bu hafta sonu izlemek için en yüksek puanlı sinema veya tiyatro etkinliğini öner."
            : kullaniciTercihi.Trim();

        string? apiKey = ApiAnahtariOku();
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            try
            {
                string bulutYaniti = await GeminiApiIleOneriGetirAsync(apiKey, istek, liste);
                if (!string.IsNullOrWhiteSpace(bulutYaniti))
                    return $"[Bulut Yapay Zeka - Gemini API]\r\n{bulutYaniti}";
            }
            catch (Exception ex)
            {
                // Bulut çağrısı başarısız olursa yerel AI motoruna kesintisiz geçiş yap
                return $"[Not: Bulut API erişimi sağlanamadı ({ex.Message}), Yerel Akıllı Öneri Motoru devreye girdi]\r\n\r\n" +
                       YerelAkilliOneriMotoru(istek, liste);
            }
        }

        return YerelAkilliOneriMotoru(istek, liste);
    }

    private static async Task<string> GeminiApiIleOneriGetirAsync(string apiKey, string kullaniciIstegi, List<Etkinlik> etkinlikler)
    {
        var katalogSb = new StringBuilder();
        foreach (var e in etkinlikler)
        {
            katalogSb.AppendLine($"- {e.EtkinlikKategoriAdi}: '{e.Baslik}' | Tür: {e.Tur} | Süre: {e.SureDakika} dk | Puan: {e.Puan}/10 | Tam Bilet: {e.FiyatHesapla(BiletTipi.Tam):C2}, Öğrenci: {e.FiyatHesapla(BiletTipi.Ogrenci):C2} | Konu: {e.Aciklama}");
        }

        string prompt =
            "Sen bir Sinema ve Tiyatro Bilet Otomasyonu yapay zeka kültür-sanat danışmanısın. " +
            "Aşağıdaki güncel vizyon/sahne listesinden kullanıcının isteğine en uygun 2 etkinliği seç, " +
            "neden uygun olduğunu ve bilet fiyat avantajlarını samimi bir Türkçe ile açıkla.\n\n" +
            $"GÜNCEL ETKİNLİKLER:\n{katalogSb}\n" +
            $"KULLANICI İSTEĞİ: {kullaniciIstegi}";

        string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";
        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[] { new { text = prompt } }
                }
            }
        };

        using var response = await _httpClient.PostAsJsonAsync(url, payload);
        response.EnsureSuccessStatusCode();

        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var text = json.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return text ?? string.Empty;
    }

    /// <summary>
    /// Doğal dil anahtar kelime, duygu/tür eşleştirme ve ağırlıklı puanlama kullanan yerel yapay zeka öneri motoru.
    /// </summary>
    private static string YerelAkilliOneriMotoru(string kullaniciIstegi, List<Etkinlik> etkinlikler)
    {
        string kucukIstek = kullaniciIstegi.ToLowerInvariant();

        var skorluListe = etkinlikler.Select(etkinlik =>
        {
            double skor = etkinlik.Puan * 10.0; // Baz kalite puanı (0 - 100)
            var gerekceler = new List<string>();

            // Kategori tercihi analizi
            if ((kucukIstek.Contains("tiyatro") || kucukIstek.Contains("sahne") || kucukIstek.Contains("oyun") || kucukIstek.Contains("perde"))
                && etkinlik is TiyatroOyunu)
            {
                skor += 35;
                gerekceler.Add("tiyatro/sahne tercihinizle doğrudan eşleşiyor");
            }

            if ((kucukIstek.Contains("sinema") || kucukIstek.Contains("film") || kucukIstek.Contains("3d") || kucukIstek.Contains("imax"))
                && etkinlik is SinemaFilmi)
            {
                skor += 35;
                gerekceler.Add("sinema/film tercihinizle doğrudan eşleşiyor");
            }

            // Duygu ve tür eşleştirmesi
            if ((kucukIstek.Contains("komedi") || kucukIstek.Contains("eğlen") || kucukIstek.Contains("neşeli") || kucukIstek.Contains("gülmek"))
                && (etkinlik.Tur.Contains("Komedi", StringComparison.OrdinalIgnoreCase) || etkinlik.Tur.Contains("Müzikal", StringComparison.OrdinalIgnoreCase)))
            {
                skor += 30;
                gerekceler.Add("eğlenceli/komedi atmosferi sunuyor");
            }

            if ((kucukIstek.Contains("müzikal") || kucukIstek.Contains("şarkı") || kucukIstek.Contains("müzik"))
                && (etkinlik is TiyatroOyunu t && t.MuzikalMi))
            {
                skor += 35;
                gerekceler.Add("canlı müzikalli sahne eseri");
            }

            if ((kucukIstek.Contains("aile") || kucukIstek.Contains("çocuk") || kucukIstek.Contains("animasyon"))
                && (etkinlik.YasSiniri <= 7 || etkinlik.Tur.Contains("Aile", StringComparison.OrdinalIgnoreCase)))
            {
                skor += 30;
                gerekceler.Add($"genel/aile izleyici kitlesine uygun (Yaş sınırı: {etkinlik.YasSiniri}+)");
            }

            if ((kucukIstek.Contains("bilim") || kucukIstek.Contains("macera") || kucukIstek.Contains("aksiyon") || kucukIstek.Contains("uzay"))
                && etkinlik.Tur.Contains("Bilim Kurgu", StringComparison.OrdinalIgnoreCase))
            {
                skor += 35;
                gerekceler.Add("bilim kurgu ve macera beklentinizi karşılıyor");
            }

            if ((kucukIstek.Contains("dram") || kucukIstek.Contains("tarih") || kucukIstek.Contains("klasik") || kucukIstek.Contains("ciddi"))
                && (etkinlik.Tur.Contains("Dram", StringComparison.OrdinalIgnoreCase) || etkinlik.Tur.Contains("Klasik", StringComparison.OrdinalIgnoreCase) || etkinlik.Tur.Contains("Trajedi", StringComparison.OrdinalIgnoreCase)))
            {
                skor += 30;
                gerekceler.Add("derinlikli dram/klasik kurguya sahip");
            }

            if ((kucukIstek.Contains("kısa") || kucukIstek.Contains("hızlı")) && etkinlik.SureDakika <= 125)
            {
                skor += 20;
                gerekceler.Add($"süresi ({etkinlik.SureDakika} dk) ideal uzunlukta");
            }

            if ((kucukIstek.Contains("öğrenci") || kucukIstek.Contains("ucuz") || kucukIstek.Contains("uygun") || kucukIstek.Contains("ekonomik")))
            {
                decimal ogrenciFiyat = etkinlik.FiyatHesapla(BiletTipi.Ogrenci);
                skor += (double)Math.Max(0, 220m - ogrenciFiyat) * 0.3;
                gerekceler.Add($"öğrenci bileti avantajlı ({ogrenciFiyat:C2})");
            }

            // Başlık veya açıklamada geçen kelime eşleşmesi
            foreach (string kelime in kucukIstek.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (kelime.Length >= 4 &&
                    (etkinlik.Baslik.Contains(kelime, StringComparison.OrdinalIgnoreCase) ||
                     etkinlik.Aciklama.Contains(kelime, StringComparison.OrdinalIgnoreCase)))
                {
                    skor += 25;
                    gerekceler.Add($"içeriğinde '{kelime}' teması yer alıyor");
                }
            }

            if (gerekceler.Count == 0)
            {
                gerekceler.Add($"yüksek izleyici memnuniyet puanına ({etkinlik.Puan:F1}/10) sahip");
            }

            return new
            {
                Etkinlik = etkinlik,
                Skor = Math.Min(99.4, skor),
                Gerekce = string.Join(", ", gerekceler.Distinct())
            };
        })
        .OrderByDescending(x => x.Skor)
        .Take(3)
        .ToList();

        var sb = new StringBuilder();
        sb.AppendLine("🤖 YAPAY ZEKA KÜLTÜR & SANAT ASİSTANI ÖNERİ RAPORU");
        sb.AppendLine($"🔎 Analiz Edilen İstek: \"{kullaniciIstegi}\"");
        sb.AppendLine(new string('─', 62));

        int sira = 1;
        foreach (var o in skorluListe)
        {
            var e = o.Etkinlik;
            sb.AppendLine($"{sira}. [{e.EtkinlikKategoriAdi}] {e.Baslik}  (Eşleşme Skoru: %{o.Skor:F1})");
            sb.AppendLine($"   • Tür & Süre : {e.Tur} | {e.SureDakika} dk | İzleyici Puanı: ⭐ {e.Puan:F1}/10");
            sb.AppendLine($"   • Neden Önerildi? : Bu eser {o.Gerekce}.");
            sb.AppendLine($"   • Bilet Fiyatları : Tam {e.FiyatHesapla(BiletTipi.Tam):C2} | Öğrenci {e.FiyatHesapla(BiletTipi.Ogrenci):C2} | VIP {e.FiyatHesapla(BiletTipi.VIP):C2}");
            sb.AppendLine($"   • Özet Konu       : {e.Aciklama}");
            sb.AppendLine();
            sira++;
        }

        return sb.ToString().TrimEnd();
    }

    public string EtkinlikOzetVeAnalizOlustur(Etkinlik etkinlik, int satilanBiletSayisi, int toplamKapasite)
    {
        double dolulukOrani = toplamKapasite > 0 ? (satilanBiletSayisi * 100.0 / toplamKapasite) : 0;
        string talepDurumu = dolulukOrani switch
        {
            >= 75 => "🔥 Çok Yüksek Talep (Ek seans açılması önerilir)",
            >= 40 => "📈 Dengeli Gişe Performansı",
            > 0 => "💡 Gelişmekte Olan Seans (Öğrenci kampanyası önerilir)",
            _ => "🆕 Yeni Açılan Gösterim"
        };

        return $"📊 AI Gişe & Etkinlik Analizi — {etkinlik.Baslik}\r\n" +
               $"• Kategori: {etkinlik.EtkinlikKategoriAdi} ({etkinlik.Tur})\r\n" +
               $"• Doluluk Oranı: %{dolulukOrani:F1} ({satilanBiletSayisi}/{toplamKapasite} Koltuk)\r\n" +
               $"• AI Tahmini: {talepDurumu}\r\n" +
               $"• Fiyatlandırma: Tam {etkinlik.FiyatHesapla(BiletTipi.Tam):C2} | Öğrenci {etkinlik.FiyatHesapla(BiletTipi.Ogrenci):C2} | VIP {etkinlik.FiyatHesapla(BiletTipi.VIP):C2}";
    }
}
