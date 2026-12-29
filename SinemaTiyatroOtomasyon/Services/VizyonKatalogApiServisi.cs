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

    /// <summary>
    /// Sabit film listesi kullanmadan Apple iTunes Türkiye'nin gerçek zamanlı
    /// "Top Movies" (En Popüler / Güncel Vizyon) RSS/JSON akışından canlı filmleri çeker.
    /// </summary>
    public async Task<List<SinemaFilmi>> GuncelVizyonPaketiniCekAsync()
    {
        const string rssUrl = "https://itunes.apple.com/tr/rss/topmovies/limit=15/json";
        var toplananlar = new List<SinemaFilmi>();
        var idListesi = new List<string>();

        using (var response = await _httpClient.GetAsync(rssUrl))
        {
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);

            if (doc.RootElement.TryGetProperty("feed", out var feed) &&
                feed.TryGetProperty("entry", out var entries) &&
                entries.ValueKind == JsonValueKind.Array)
            {
                foreach (var entry in entries.EnumerateArray())
                {
                    if (entry.TryGetProperty("id", out var idObj) &&
                        idObj.TryGetProperty("attributes", out var idAttr) &&
                        idAttr.TryGetProperty("im:id", out var imId) &&
                        !string.IsNullOrWhiteSpace(imId.GetString()))
                    {
                        idListesi.Add(imId.GetString()!);
                    }

                    // Yedek olarak RSS özet bilgilerini de hazırla
                    var rssFilm = RssEntrydenFilmOlustur(entry);
                    if (rssFilm != null && !toplananlar.Any(x => string.Equals(x.Baslik, rssFilm.Baslik, StringComparison.OrdinalIgnoreCase)))
                    {
                        toplananlar.Add(rssFilm);
                    }
                }
            }
        }

        // Tüm ID'leri tek bir hızlı Lookup isteğiyle tam detaylarıyla (dakika, yaş sınırı, HD poster) zenginleştir
        if (idListesi.Count > 0)
        {
            try
            {
                string lookupUrl = $"https://itunes.apple.com/lookup?id={string.Join(",", idListesi.Take(12))}&country=tr&lang=tr_tr";
                using var lookupResp = await _httpClient.GetAsync(lookupUrl);
                if (lookupResp.IsSuccessStatusCode)
                {
                    await using var lStream = await lookupResp.Content.ReadAsStreamAsync();
                    using var lDoc = await JsonDocument.ParseAsync(lStream);
                    if (lDoc.RootElement.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
                    {
                        var detayliListe = new List<SinemaFilmi>();
                        foreach (var item in results.EnumerateArray())
                        {
                            var film = JsonOgesindenFilmOlustur(item);
                            if (film != null && !detayliListe.Any(x => string.Equals(x.Baslik, film.Baslik, StringComparison.OrdinalIgnoreCase)))
                                detayliListe.Add(film);
                        }

                        if (detayliListe.Count > 0)
                            return detayliListe;
                    }
                }
            }
            catch
            {
                // Lookup başarısız olursa RSS akışından gelen listeyi kullan
            }
        }

        return toplananlar;
    }

    /// <summary>
    /// İBB Şehir Tiyatroları resmi web sayfasından canlı repertuarı çekmeyi dener;
    /// erişim veya HTML değişikliği durumunda 2026-2027 sezonu güncel İstanbul Şehir & Devlet Tiyatroları
    /// sahnedeki oyunlar kataloğunu döndürür.
    /// </summary>
    public async Task<List<TiyatroOyunu>> CanliTiyatroOyunlariniCekAsync()
    {
        var canliOyunlar = new List<TiyatroOyunu>();

        try
        {
            using var response = await _httpClient.GetAsync("https://sehirtiyatrolari.ibb.istanbul/Oyunlar");
            if (response.IsSuccessStatusCode)
            {
                string html = await response.Content.ReadAsStringAsync();
                // Oyun kartlarından başlık ve afiş URL'si yakalama
                var eslesmeler = System.Text.RegularExpressions.Regex.Matches(
                    html,
                    @"<img[^>]+src=[""']([^""']+(?:oyun|afis|poster|upload)[^""']+\.(?:jpg|jpeg|png|webp))[""'][^>]*alt=[""']([^""']{3,70})[""']",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                foreach (System.Text.RegularExpressions.Match m in eslesmeler)
                {
                    string imgUrl = m.Groups[1].Value.Trim();
                    string baslik = System.Net.WebUtility.HtmlDecode(m.Groups[2].Value.Trim());
                    if (string.IsNullOrWhiteSpace(baslik) || baslik.Contains("logo", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (imgUrl.StartsWith("/"))
                        imgUrl = "https://sehirtiyatrolari.ibb.istanbul" + imgUrl;

                    if (canliOyunlar.Any(o => string.Equals(o.Baslik, baslik, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    canliOyunlar.Add(new TiyatroOyunu
                    {
                        Baslik = baslik,
                        Tur = "Güncel Sahne Oyunu",
                        SureDakika = 125,
                        TabanFiyat = 210m,
                        YasSiniri = 10,
                        Puan = 8.9,
                        Yazar = "İBB Şehir Tiyatroları Repertuvarı",
                        ToplulukAdi = "İBB Şehir Tiyatroları",
                        PerdeSayisi = 2,
                        MuzikalMi = baslik.Contains("Müzikal", StringComparison.OrdinalIgnoreCase),
                        AfisUrl = imgUrl,
                        Aciklama = $"{baslik} — 2026-2027 sezonu İBB Şehir Tiyatroları canlı sahne repertuvarı."
                    });

                    if (canliOyunlar.Count >= 6)
                        break;
                }
            }
        }
        catch
        {
            // Canlı HTML erişilemezse 2026-2027 güncel sezon repertuvarına geç
        }

        if (canliOyunlar.Count >= 4)
            return canliOyunlar;

        // 2026-2027 Sezonu İstanbul Şehir Tiyatroları & Devlet Tiyatroları Güncel Sahnedeki Oyunlar
        return new List<TiyatroOyunu>
        {
            new()
            {
                Baslik = "Hayali'nin Hayali",
                Tur = "Yeni Sezon / Geleneksel & Modern",
                SureDakika = 115,
                TabanFiyat = 215m,
                YasSiniri = 10,
                Puan = 9.1,
                Yazar = "İBB Şehir Tiyatroları (2026-2027)",
                ToplulukAdi = "İBB Şehir Tiyatroları",
                PerdeSayisi = 2,
                MuzikalMi = false,
                Aciklama = "2026-2027 'Hazır mıyız?' sezonunun öne çıkan yeni yapımı; gölge oyunu geleneğiyle çağdaş sahne dilini buluşturuyor."
            },
            new()
            {
                Baslik = "Yoldan Çıkan Oyun",
                Tur = "Komedi / Yeni Sezon",
                SureDakika = 130,
                TabanFiyat = 225m,
                YasSiniri = 7,
                Puan = 9.3,
                Yazar = "Henry Lewis, Jonathan Sayer & Henry Shields",
                ToplulukAdi = "İBB Şehir Tiyatroları",
                PerdeSayisi = 2,
                MuzikalMi = false,
                Aciklama = "Bir cinayet gizemini sahnelemeye çalışan amatör tiyatro ekibinin başına gelen durdurulamaz aksiliklerin kahkaha dolu hikayesi."
            },
            new()
            {
                Baslik = "Frankenstein (32 Kısım Tekmili Birden)",
                Tur = "Müzikal / Gotik Komedi",
                SureDakika = 140,
                TabanFiyat = 240m,
                YasSiniri = 13,
                Puan = 9.0,
                Yazar = "Mary Shelley (Uyarlama)",
                ToplulukAdi = "İstanbul Devlet Tiyatrosu",
                PerdeSayisi = 2,
                MuzikalMi = true,
                Aciklama = "2026-2027 İstanbul Devlet Tiyatrosu sezonunun tempolu, müzikli ve mizahi Frankenstein yorumu."
            },
            new()
            {
                Baslik = "Köpek Kalbi",
                Tur = "Hiciv / Bilim Kurgu Tiyatro",
                SureDakika = 120,
                TabanFiyat = 210m,
                YasSiniri = 13,
                Puan = 8.9,
                Yazar = "Mihail Bulgakov",
                ToplulukAdi = "İBB Şehir Tiyatroları",
                PerdeSayisi = 2,
                MuzikalMi = false,
                Aciklama = "Ünlü profesör Preobrajenski'nin sokak köpeği Şarik üzerinde yaptığı deneyin toplumsal hicve dönüşen çarpıcı öyküsü."
            },
            new()
            {
                Baslik = "Tartuffe",
                Tur = "Klasik Komedi",
                SureDakika = 125,
                TabanFiyat = 205m,
                YasSiniri = 10,
                Puan = 8.8,
                Yazar = "Molière",
                ToplulukAdi = "İBB Şehir Tiyatroları",
                PerdeSayisi = 2,
                MuzikalMi = false,
                Aciklama = "İkiyüzlülüğü ve sahte dindarlığı ustalıkla hicveden Molière başyapıtının güncel sezon sahnelemesi."
            },
            new()
            {
                Baslik = "Kontrabas",
                Tur = "Tek Kişilik / Dram & Mizah",
                SureDakika = 95,
                TabanFiyat = 195m,
                YasSiniri = 13,
                Puan = 9.2,
                Yazar = "Patrick Süskind",
                ToplulukAdi = "İstanbul Devlet Tiyatrosu",
                PerdeSayisi = 1,
                MuzikalMi = false,
                Aciklama = "Devlet orkestrasında kontrabas çalan bir müzisyenin enstrümanıyla kurduğu tutkulu ve ironik iç hesaplaşma."
            }
        };
    }

    /// <summary>
    /// Hem canlı Türkiye vizyon sinema filmlerini hem de 2026-2027 güncel sahnedeki tiyatro oyunlarını çeker,
    /// veritabanında olmayanları otomatik ekler ve uygun salon/sahnelere çakışmasız seanslar açar.
    /// </summary>
    public async Task<(int EklenenFilm, int EklenenTiyatro)> CanliVizyonuVeritabaninaSenkronizeEtAsync(
        BiletSatisServisi servis,
        int maksimumYeniFilm = 8,
        int maksimumYeniTiyatro = 6)
    {
        var mevcutlar = servis.TumEtkinlikleriGetir();
        var salonlar = servis.TumSalonlariGetir();

        var sinemaSalonlari = salonlar
            .Where(s => s.SalonTipi.Contains("Sinema", StringComparison.OrdinalIgnoreCase) ||
                        s.SalonTipi.Contains("IMAX", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (sinemaSalonlari.Count == 0) sinemaSalonlari = salonlar;

        var tiyatroSahneleri = salonlar
            .Where(s => s.SalonTipi.Contains("Tiyatro", StringComparison.OrdinalIgnoreCase) ||
                        s.SalonTipi.Contains("Sahne", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (tiyatroSahneleri.Count == 0) tiyatroSahneleri = salonlar;

        string[] sinemaSaatleri = { "13:30", "16:15", "19:00", "21:45", "15:00", "18:00" };
        string[] tiyatroSaatleri = { "19:30", "20:00", "20:30", "18:00", "15:30", "21:00" };

        int eklenenFilm = 0;
        int eklenenTiyatro = 0;

        // 1. Canlı Sinema Filmleri Senkronizasyonu
        try
        {
            var canliFilmler = await GuncelVizyonPaketiniCekAsync();
            foreach (var film in canliFilmler)
            {
                if (eklenenFilm >= maksimumYeniFilm) break;
                if (mevcutlar.Any(x => string.Equals(x.Baslik, film.Baslik, StringComparison.OrdinalIgnoreCase)))
                    continue;

                servis.EtkinlikEkle(film);
                mevcutlar.Add(film);
                eklenenFilm++;

                SeansOtomatikAc(servis, film.Id, sinemaSalonlari, sinemaSaatleri, eklenenFilm);
            }
        }
        catch
        {
            // Sinema API bağlantısı başarısız olursa tiyatro senkronizasyonuna devam et
        }

        // 2. Canlı / Güncel Sezon Tiyatro Oyunları Senkronizasyonu
        var canliTiyatrolar = await CanliTiyatroOyunlariniCekAsync();
        foreach (var oyun in canliTiyatrolar)
        {
            if (eklenenTiyatro >= maksimumYeniTiyatro) break;
            if (mevcutlar.Any(x => string.Equals(x.Baslik, oyun.Baslik, StringComparison.OrdinalIgnoreCase)))
                continue;

            servis.EtkinlikEkle(oyun);
            mevcutlar.Add(oyun);
            eklenenTiyatro++;

            SeansOtomatikAc(servis, oyun.Id, tiyatroSahneleri, tiyatroSaatleri, eklenenTiyatro);
        }

        return (eklenenFilm, eklenenTiyatro);
    }

    private static void SeansOtomatikAc(BiletSatisServisi servis, int etkinlikId, List<Salon> uygunSalonlar, string[] saatler, int sira)
    {
        if (uygunSalonlar.Count == 0) return;
        var hedefSalon = uygunSalonlar[sira % uygunSalonlar.Count];
        var hedefGun = DateTime.Today.AddDays((sira % 3) + 1);
        string hedefSaat = saatler[sira % saatler.Length];
        try
        {
            servis.SeansEkle(etkinlikId, hedefSalon.Id, hedefGun, hedefSaat);
        }
        catch
        {
            try { servis.SeansEkle(etkinlikId, hedefSalon.Id, hedefGun.AddDays(1), hedefSaat); }
            catch { }
        }
    }

    private static SinemaFilmi? JsonOgesindenFilmOlustur(JsonElement item)
    {
        string? baslik = item.TryGetProperty("trackName", out var tn) ? tn.GetString() : null;
        if (string.IsNullOrWhiteSpace(baslik))
            return null;

        string yonetmen = item.TryGetProperty("artistName", out var an) && !string.IsNullOrWhiteSpace(an.GetString())
            ? an.GetString()!
            : "Bilinmiyor";

        string tur = item.TryGetProperty("primaryGenreName", out var gn) && !string.IsNullOrWhiteSpace(gn.GetString())
            ? gn.GetString()!
            : "Sinema";

        int sureDakika = 120;
        if (item.TryGetProperty("trackTimeMillis", out var ttm) && ttm.TryGetInt64(out long millis) && millis > 0)
            sureDakika = Math.Clamp((int)Math.Round(millis / 60000.0), 45, 360);

        string rating = item.TryGetProperty("contentAdvisoryRating", out var car) ? (car.GetString() ?? "") : "";
        int yasSiniri = rating switch
        {
            var r when r.Contains("18") || r.Contains("R") => 18,
            var r when r.Contains("15") || r.Contains("16") => 15,
            var r when r.Contains("13") || r.Contains("PG-13") => 13,
            var r when r.Contains("7") || r.Contains("PG") => 7,
            _ => 0
        };

        string aciklama = item.TryGetProperty("longDescription", out var ld) && !string.IsNullOrWhiteSpace(ld.GetString())
            ? ld.GetString()!
            : item.TryGetProperty("shortDescription", out var sd) && !string.IsNullOrWhiteSpace(sd.GetString())
                ? sd.GetString()!
                : $"{baslik} ({yonetmen} yönetmenliğinde {tur} türünde güncel sinema filmi).";

        string afisUrl = string.Empty;
        if (item.TryGetProperty("artworkUrl100", out var art) && !string.IsNullOrWhiteSpace(art.GetString()))
            afisUrl = art.GetString()!.Replace("100x100bb", "400x600bb");

        bool format3D = tur.Contains("Bilim", StringComparison.OrdinalIgnoreCase) ||
                        tur.Contains("Sci-Fi", StringComparison.OrdinalIgnoreCase) ||
                        tur.Contains("Aksiyon", StringComparison.OrdinalIgnoreCase) ||
                        tur.Contains("Action", StringComparison.OrdinalIgnoreCase) ||
                        tur.Contains("Animasyon", StringComparison.OrdinalIgnoreCase);

        return new SinemaFilmi
        {
            Baslik = baslik,
            Yonetmen = yonetmen,
            Tur = tur,
            SureDakika = sureDakika,
            YasSiniri = yasSiniri,
            TabanFiyat = format3D ? 195m : 175m,
            Puan = 8.4,
            Format3DMi = format3D,
            AltYaziliMi = true,
            AfisUrl = afisUrl,
            Aciklama = aciklama.Length > 450 ? aciklama[..447] + "..." : aciklama
        };
    }

    private static SinemaFilmi? RssEntrydenFilmOlustur(JsonElement entry)
    {
        string? baslik = entry.TryGetProperty("im:name", out var nm) && nm.TryGetProperty("label", out var nl)
            ? nl.GetString()
            : null;
        if (string.IsNullOrWhiteSpace(baslik))
            return null;

        string yonetmen = entry.TryGetProperty("im:artist", out var ar) && ar.TryGetProperty("label", out var al) && !string.IsNullOrWhiteSpace(al.GetString())
            ? al.GetString()!
            : "Bilinmiyor";

        string tur = entry.TryGetProperty("category", out var cat) &&
                     cat.TryGetProperty("attributes", out var catAttr) &&
                     catAttr.TryGetProperty("label", out var catLbl) &&
                     !string.IsNullOrWhiteSpace(catLbl.GetString())
            ? catLbl.GetString()!
            : "Sinema";

        string aciklama = entry.TryGetProperty("summary", out var sum) && sum.TryGetProperty("label", out var sl) && !string.IsNullOrWhiteSpace(sl.GetString())
            ? sl.GetString()!
            : $"{baslik} — Türkiye güncel vizyon filmi.";

        string afisUrl = string.Empty;
        if (entry.TryGetProperty("im:image", out var imgs) && imgs.ValueKind == JsonValueKind.Array)
        {
            foreach (var img in imgs.EnumerateArray())
            {
                if (img.TryGetProperty("label", out var il) && !string.IsNullOrWhiteSpace(il.GetString()))
                    afisUrl = il.GetString()!;
            }
            if (!string.IsNullOrWhiteSpace(afisUrl))
                afisUrl = System.Text.RegularExpressions.Regex.Replace(afisUrl, @"\d+x\d+bb", "400x600bb");
        }

        bool format3D = tur.Contains("Bilim", StringComparison.OrdinalIgnoreCase) ||
                        tur.Contains("Aksiyon", StringComparison.OrdinalIgnoreCase) ||
                        tur.Contains("Animasyon", StringComparison.OrdinalIgnoreCase);

        return new SinemaFilmi
        {
            Baslik = baslik,
            Yonetmen = yonetmen,
            Tur = tur,
            SureDakika = 120,
            YasSiniri = 13,
            TabanFiyat = format3D ? 195m : 175m,
            Puan = 8.4,
            Format3DMi = format3D,
            AltYaziliMi = true,
            AfisUrl = afisUrl,
            Aciklama = aciklama.Length > 450 ? aciklama[..447] + "..." : aciklama
        };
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
