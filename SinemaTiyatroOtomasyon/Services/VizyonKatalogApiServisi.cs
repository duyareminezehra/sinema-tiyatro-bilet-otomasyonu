using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Services;

/// <summary>
/// Apple iTunes Türkiye Sinema Katalog API'sini kullanarak internetten canlı film bilgilerini
/// ve yüksek çözünürlüklü orijinal sinema afişlerini (posterlerini) çeken servis.
/// </summary>
public class VizyonKatalogApiServisi : IVizyonKatalogServisi
{
    private static readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    private static readonly Dictionary<string, Image> _afisOnbellegi = new(StringComparer.OrdinalIgnoreCase);

    static VizyonKatalogApiServisi()
    {
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("SinemaTiyatroOtomasyon/2.0");
    }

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

            int sureDakika = 120;
            if (item.TryGetProperty("trackTimeMillis", out var ttm) && ttm.TryGetInt64(out long millis) && millis > 0)
            {
                int hesaplanan = (int)Math.Round(millis / 60000.0);
                sureDakika = Math.Clamp(hesaplanan, 45, 360);
            }

            string rating = item.TryGetProperty("contentAdvisoryRating", out var car) ? (car.GetString() ?? "") : "";
            int yasSiniri = rating switch
            {
                var r when r.Contains("18") || r.Contains("R") => 18,
                var r when r.Contains("15") || r.Contains("16") => 15,
                var r when r.Contains("13") || r.Contains("PG-13") => 13,
                var r when r.Contains("7") || r.Contains("PG") => 7,
                _ => 0
            };

            string aciklama;
            if (item.TryGetProperty("longDescription", out var ld) && !string.IsNullOrWhiteSpace(ld.GetString()))
                aciklama = ld.GetString()!;
            else if (item.TryGetProperty("shortDescription", out var sd) && !string.IsNullOrWhiteSpace(sd.GetString()))
                aciklama = sd.GetString()!;
            else
                aciklama = $"{baslik} ({yonetmen} tarafından yönetilen {tur} türünde sinema filmi).";

            // Yüksek çözünürlüklü poster URL'sini al (100x100 yerine 400x600 poster)
            string afisUrl = string.Empty;
            if (item.TryGetProperty("artworkUrl100", out var art) && !string.IsNullOrWhiteSpace(art.GetString()))
            {
                afisUrl = art.GetString()!.Replace("100x100bb", "400x600bb");
            }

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
                Puan = 8.5,
                Format3DMi = format3D,
                AltYaziliMi = true,
                AfisUrl = afisUrl,
                Aciklama = aciklama.Length > 450 ? aciklama[..447] + "..." : aciklama
            });
        }

        return filmler;
    }

    public async Task<List<SinemaFilmi>> GuncelVizyonPaketiniCekAsync()
    {
        string[] populerSorgular = { "Gladiator II", "Venom", "Wild Robot", "Interstellar", "Deadpool" };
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

    /// <summary>
    /// Etkinliğin gerçek sinema posterini internetten indirir veya tiyatro oyunları için
    /// özel sahne tasarımlı sanatsal poster görseli üretir.
    /// </summary>
    public async Task<Image> EtkinlikAfisiGetirAsync(Etkinlik etkinlik, int genislik = 180, int yukseklik = 250)
    {
        string anahtar = $"{etkinlik.Baslik}_{genislik}x{yukseklik}";
        if (_afisOnbellegi.TryGetValue(anahtar, out var hazirGorsel))
            return hazirGorsel;

        string? url = etkinlik.AfisUrl;

        // Eğer sinema filmiyse ve henüz poster URL'si yoksa internetten başlığıyla otomatik bul
        if (string.IsNullOrWhiteSpace(url) && etkinlik is SinemaFilmi)
        {
            try
            {
                string temizBaslik = etkinlik.Baslik.Split('(')[0].Split(':')[0].Trim();
                var bulunan = await InternettenFilmAraAsync(temizBaslik);
                url = bulunan.FirstOrDefault()?.AfisUrl;
                if (!string.IsNullOrWhiteSpace(url))
                {
                    etkinlik.AfisUrl = url;
                }
            }
            catch
            {
                // İnternet yoksa özel çizim afişe geç
            }
        }

        if (!string.IsNullOrWhiteSpace(url) && url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                byte[] bytes = await _httpClient.GetByteArrayAsync(url);
                using var ms = new MemoryStream(bytes);
                using var ham = Image.FromStream(ms);
                var boyutlandirilmis = new Bitmap(genislik, yukseklik);
                using (var g = Graphics.FromImage(boyutlandirilmis))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawImage(ham, 0, 0, genislik, yukseklik);
                }
                _afisOnbellegi[anahtar] = boyutlandirilmis;
                return boyutlandirilmis;
            }
            catch
            {
                // İndirme başarısız olursa sanatsal poster üret
            }
        }

        var uretilen = SanatsalAfisCiz(etkinlik, genislik, yukseklik);
        _afisOnbellegi[anahtar] = uretilen;
        return uretilen;
    }

    /// <summary>
    /// Tiyatro oyunları veya çevrimdışı filmler için kadife/altın sahne konseptli özel afiş çizer.
    /// </summary>
    public static Image SanatsalAfisCiz(Etkinlik etkinlik, int genislik = 180, int yukseklik = 250)
    {
        var bmp = new Bitmap(genislik, yukseklik);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        bool tiyatroMu = etkinlik is TiyatroOyunu;
        Color ustRenk = tiyatroMu ? Color.FromArgb(127, 29, 29) : Color.FromArgb(15, 23, 42);
        Color altRenk = tiyatroMu ? Color.FromArgb(24, 10, 15) : Color.FromArgb(30, 58, 138);
        Color vurguRenk = tiyatroMu ? Color.FromArgb(251, 191, 36) : Color.FromArgb(56, 189, 248);

        using (var bgBrush = new LinearGradientBrush(new Rectangle(0, 0, genislik, yukseklik), ustRenk, altRenk, LinearGradientMode.Vertical))
        {
            g.FillRectangle(bgBrush, 0, 0, genislik, yukseklik);
        }

        // Dekoratif sahne ışığı halkaları
        using (var spotBrush = new SolidBrush(Color.FromArgb(24, vurguRenk)))
        {
            g.FillEllipse(spotBrush, -30, -30, genislik + 60, 150);
        }

        // Altın çerçeve
        using (var cercevePen = new Pen(Color.FromArgb(140, vurguRenk), 2))
        {
            g.DrawRectangle(cercevePen, 8, 8, genislik - 16, yukseklik - 16);
        }

        // Üst kategori rozeti
        string ustEtiket = tiyatroMu ? "🎭 SAHNE KLASİĞİ" : "🎬 VİZYON FİLMİ";
        using (var rozetFont = new Font("Segoe UI", 8F, FontStyle.Bold))
        using (var vurguBrush = new SolidBrush(vurguRenk))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(ustEtiket, rozetFont, vurguBrush, new RectangleF(10, 20, genislik - 20, 20), sf);
        }

        // Orta büyük ikon
        using (var ikonFont = new Font("Segoe UI Emoji", 28F, FontStyle.Regular))
        using (var beyazBrush = new SolidBrush(Color.FromArgb(220, Color.White)))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(tiyatroMu ? "🎭" : "🎬", ikonFont, beyazBrush, new RectangleF(10, 48, genislik - 20, 56), sf);
        }

        // Eser Başlığı
        using (var baslikFont = new Font("Georgia", 12F, FontStyle.Bold))
        using (var beyazBrush = new SolidBrush(Color.White))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(etkinlik.Baslik, baslikFont, beyazBrush, new RectangleF(14, 108, genislik - 28, 72), sf);
        }

        // Alt Tür ve Puan bilgisi
        using (var altFont = new Font("Segoe UI", 8.5F, FontStyle.Regular))
        using (var griBrush = new SolidBrush(Color.FromArgb(226, 232, 240)))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(etkinlik.Tur, altFont, griBrush, new RectangleF(10, yukseklik - 62, genislik - 20, 22), sf);
        }

        using (var puanFont = new Font("Segoe UI", 9F, FontStyle.Bold))
        using (var altinBrush = new SolidBrush(Color.FromArgb(251, 191, 36)))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString($"★ {etkinlik.Puan:F1}/10  •  {etkinlik.TabanFiyat:C0}", puanFont, altinBrush, new RectangleF(10, yukseklik - 36, genislik - 20, 20), sf);
        }

        return bmp;
    }
}
