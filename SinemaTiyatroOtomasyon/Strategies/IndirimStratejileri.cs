using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Strategies;

/// <summary>
/// İndirim hesaplamasının sonucunu kapsülleyen değer nesnesi (Record).
/// </summary>
public sealed record IndirimSonucu(
    decimal BazFiyat,
    decimal IndirimTutari,
    decimal SonTutar,
    string UygulananKampanya,
    bool KampanyaUygulandiMi,
    string BilgilendirmeNotu);

/// <summary>
/// Strateji 1: Standart Tarife (Ek kampanya indirimi uygulanmaz).
/// </summary>
public class IndirimYokStratejisi : IIndirimStratejisi
{
    public string KampanyaAdi => "Standart Tarife (Kampanya Yok)";
    public string Aciklama => "Ek kampanya uygulanmadan bilet türüne göre standart fiyat geçerlidir.";

    public bool UygulanabilirMi(Seans seans, Musteri? musteri, BiletTipi biletTipi) => true;

    public decimal IndirimliFiyatHesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => decimal.Round(bazFiyat, 2);
}

/// <summary>
/// Strateji 2: Çarşamba Halk Günü Kampanyası (%25 İndirim).
/// </summary>
public class HalkGunuIndirimi : IIndirimStratejisi
{
    public string KampanyaAdi => "Çarşamba Halk Günü (%25)";
    public string Aciklama => "Çarşamba günkü tüm sinema ve tiyatro seanslarında %25 indirim sağlar.";

    public bool UygulanabilirMi(Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => seans.SeansTarihi.DayOfWeek == DayOfWeek.Wednesday;

    public decimal IndirimliFiyatHesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => UygulanabilirMi(seans, musteri, biletTipi) ? decimal.Round(bazFiyat * 0.75m, 2) : bazFiyat;
}

/// <summary>
/// Strateji 3: Sadakat Üyesi Kampanyası (100+ Puanlı Müşterilere %15 İndirim).
/// </summary>
public class SadakatPuaniIndirimi : IIndirimStratejisi
{
    public const int MinimumPuan = 100;

    public string KampanyaAdi => "Sadakat Üyesi (%15)";
    public string Aciklama => $"En az {MinimumPuan} sadakat puanına sahip izleyicilere %15 ek indirim sağlar.";

    public bool UygulanabilirMi(Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => musteri != null && musteri.SadakatPuani >= MinimumPuan;

    public decimal IndirimliFiyatHesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => UygulanabilirMi(seans, musteri, biletTipi) ? decimal.Round(bazFiyat * 0.85m, 2) : bazFiyat;
}

/// <summary>
/// Strateji 4: Gündüz Matine Kampanyası (Saat 17:00 öncesi seanslarda %20 İndirim).
/// </summary>
public class MatineIndirimi : IIndirimStratejisi
{
    public string KampanyaAdi => "Gündüz Matine (%20)";
    public string Aciklama => "Saat 17:00'den önce başlayan gündüz seanslarında %20 indirim uygular.";

    public bool UygulanabilirMi(Seans seans, Musteri? musteri, BiletTipi biletTipi)
    {
        if (TimeSpan.TryParse(seans.SeansSaati, out var saat))
            return saat < new TimeSpan(17, 0, 0);
        return false;
    }

    public decimal IndirimliFiyatHesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => UygulanabilirMi(seans, musteri, biletTipi) ? decimal.Round(bazFiyat * 0.80m, 2) : bazFiyat;
}

/// <summary>
/// Strateji 5: Tiyatro Sever Özel Kampanyası (Tüm Tiyatro Oyunlarında %15 Ek İndirim).
/// </summary>
public class TiyatroSeverKampanyasi : IIndirimStratejisi
{
    public string KampanyaAdi => "Tiyatro Sever Özel (%15)";
    public string Aciklama => "Sahne sanatlarını desteklemek amacıyla tüm tiyatro oyunlarında %15 indirim sağlar.";

    public bool UygulanabilirMi(Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => seans.Etkinlik is TiyatroOyunu;

    public decimal IndirimliFiyatHesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => UygulanabilirMi(seans, musteri, biletTipi) ? decimal.Round(bazFiyat * 0.85m, 2) : bazFiyat;
}

/// <summary>
/// Strateji 6: VIP İlk Gece / Özel Gösterim İndirimi (VIP biletlerde %10 avantaj).
/// </summary>
public class VipOzelIndirimi : IIndirimStratejisi
{
    public string KampanyaAdi => "VIP Kulüp Avantajı (%10)";
    public string Aciklama => "VIP / Protokol koltuk tercih eden izleyicilere %10 kulüp indirimi uygular.";

    public bool UygulanabilirMi(Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => biletTipi == BiletTipi.VIP;

    public decimal IndirimliFiyatHesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => UygulanabilirMi(seans, musteri, biletTipi) ? decimal.Round(bazFiyat * 0.90m, 2) : bazFiyat;
}

/// <summary>
/// Akıllı Bileşik Strateji: Seçilen seans, izleyici ve bilet tipi için uygun olan
/// tüm stratejileri değerlendirir ve izleyiciye en yüksek indirimi sağlayan kampanyayı otomatik seçer.
/// </summary>
public class OtomatikEnIyiKampanyaStratejisi : IIndirimStratejisi
{
    private readonly List<IIndirimStratejisi> _adayStratejiler;

    public OtomatikEnIyiKampanyaStratejisi(IEnumerable<IIndirimStratejisi> adayStratejiler)
    {
        _adayStratejiler = adayStratejiler.ToList();
    }

    public string KampanyaAdi => "✨ Otomatik En Avantajlı Kampanya";
    public string Aciklama => "Koşulları sağlayan tüm kampanyalar arasından en yüksek indirimi otomatik uygular.";

    public bool UygulanabilirMi(Seans seans, Musteri? musteri, BiletTipi biletTipi)
        => EnIyiStratejiyiBul(seans, musteri, biletTipi) != null;

    public IIndirimStratejisi? EnIyiStratejiyiBul(Seans seans, Musteri? musteri, BiletTipi biletTipi)
    {
        decimal referansFiyat = 100m;
        return _adayStratejiler
            .Where(s => s.UygulanabilirMi(seans, musteri, biletTipi))
            .OrderBy(s => s.IndirimliFiyatHesapla(referansFiyat, seans, musteri, biletTipi))
            .FirstOrDefault();
    }

    public decimal IndirimliFiyatHesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi)
    {
        var enIyi = EnIyiStratejiyiBul(seans, musteri, biletTipi);
        return enIyi != null ? enIyi.IndirimliFiyatHesapla(bazFiyat, seans, musteri, biletTipi) : bazFiyat;
    }
}

/// <summary>
/// Strategy Tasarım Deseni Bağlam (Context) Sınıfı.
/// Aktif indirim stratejisini yönetir ve bilet fiyatını seçilen stratejiye göre hesaplar.
/// </summary>
public class IndirimYoneticisi
{
    private IIndirimStratejisi _aktifStrateji;
    private readonly List<IIndirimStratejisi> _temelKampanyalar;

    public IndirimYoneticisi(IIndirimStratejisi? baslangicStratejisi = null)
    {
        _temelKampanyalar = new List<IIndirimStratejisi>
        {
            new HalkGunuIndirimi(),
            new MatineIndirimi(),
            new SadakatPuaniIndirimi(),
            new TiyatroSeverKampanyasi(),
            new VipOzelIndirimi()
        };

        _aktifStrateji = baslangicStratejisi ?? new OtomatikEnIyiKampanyaStratejisi(_temelKampanyalar);
    }

    public void StratejiBelirle(IIndirimStratejisi strateji)
    {
        _aktifStrateji = strateji ?? throw new ArgumentNullException(nameof(strateji));
    }

    /// <summary>
    /// Kullanıcı arayüzünde listelenecek tüm kampanya stratejilerini döndürür.
    /// </summary>
    public List<IIndirimStratejisi> TumStratejileriGetir()
    {
        var liste = new List<IIndirimStratejisi>
        {
            new OtomatikEnIyiKampanyaStratejisi(_temelKampanyalar),
            new IndirimYokStratejisi()
        };
        liste.AddRange(_temelKampanyalar);
        return liste;
    }

    /// <summary>
    /// Seçili stratejiyi uygulayarak baz fiyat, indirim tutarı ve son tutarı döndürür.
    /// </summary>
    public IndirimSonucu Hesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi)
    {
        decimal yuvarlanmisBaz = decimal.Round(bazFiyat, 2);

        if (_aktifStrateji is OtomatikEnIyiKampanyaStratejisi oto)
        {
            var enIyi = oto.EnIyiStratejiyiBul(seans, musteri, biletTipi);
            if (enIyi == null)
            {
                return new IndirimSonucu(
                    yuvarlanmisBaz,
                    0m,
                    yuvarlanmisBaz,
                    "Standart Tarife",
                    false,
                    "Bu seans/izleyici için ek kampanya koşulu oluşmadı.");
            }

            decimal sonFiyat = enIyi.IndirimliFiyatHesapla(yuvarlanmisBaz, seans, musteri, biletTipi);
            decimal indirim = decimal.Round(yuvarlanmisBaz - sonFiyat, 2);
            return new IndirimSonucu(
                yuvarlanmisBaz,
                indirim,
                sonFiyat,
                enIyi.KampanyaAdi,
                indirim > 0,
                $"Otomatik uygulandı: {enIyi.KampanyaAdi} (-{indirim:C2})");
        }

        if (_aktifStrateji is IndirimYokStratejisi)
        {
            return new IndirimSonucu(
                yuvarlanmisBaz,
                0m,
                yuvarlanmisBaz,
                "Standart Tarife",
                false,
                "Standart tarife seçili.");
        }

        if (!_aktifStrateji.UygulanabilirMi(seans, musteri, biletTipi))
        {
            return new IndirimSonucu(
                yuvarlanmisBaz,
                0m,
                yuvarlanmisBaz,
                "Standart Tarife",
                false,
                $"Koşul sağlanmadı: {_aktifStrateji.Aciklama}");
        }

        decimal indirimliTutar = _aktifStrateji.IndirimliFiyatHesapla(yuvarlanmisBaz, seans, musteri, biletTipi);
        decimal indirimTutari = decimal.Round(yuvarlanmisBaz - indirimliTutar, 2);

        return new IndirimSonucu(
            yuvarlanmisBaz,
            indirimTutari,
            indirimliTutar,
            _aktifStrateji.KampanyaAdi,
            indirimTutari > 0,
            $"{_aktifStrateji.KampanyaAdi} uygulandı (-{indirimTutari:C2})");
    }
}
