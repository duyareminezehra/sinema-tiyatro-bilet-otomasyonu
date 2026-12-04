using SinemaTiyatroOtomasyon.Interfaces;

namespace SinemaTiyatroOtomasyon.Models;

/// <summary>
/// Sinema filmi ve tiyatro oyunu sınıflarının türediği soyut (abstract) etkinlik sınıfı.
/// Kapsülleme (Encapsulation), Kalıtım (Inheritance) ve Çok Biçimlilik (Polymorphism) ilkelerini uygular.
/// </summary>
public abstract class Etkinlik : BaseEntity, IFiyatHesaplanabilir
{
    private string _baslik = string.Empty;
    private int _sureDakika = 90;
    private decimal _tabanFiyat = 150m;
    private int _yasSiniri = 0;
    private double _puan = 8.0;

    public string Baslik
    {
        get => _baslik;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Etkinlik başlığı boş bırakılamaz.");
            _baslik = value.Trim();
        }
    }

    public string Tur { get; set; } = "Genel";

    public int SureDakika
    {
        get => _sureDakika;
        set
        {
            if (value < 15 || value > 400)
                throw new ArgumentOutOfRangeException(nameof(SureDakika), "Etkinlik süresi 15 ile 400 dakika arasında olmalıdır.");
            _sureDakika = value;
        }
    }

    public decimal TabanFiyat
    {
        get => _tabanFiyat;
        set
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(nameof(TabanFiyat), "Taban bilet fiyatı 0'dan büyük olmalıdır.");
            _tabanFiyat = decimal.Round(value, 2);
        }
    }

    public int YasSiniri
    {
        get => _yasSiniri;
        set
        {
            if (value < 0 || value > 21)
                throw new ArgumentOutOfRangeException(nameof(YasSiniri), "Yaş sınırı 0 ile 21 arasında olmalıdır.");
            _yasSiniri = value;
        }
    }

    public double Puan
    {
        get => _puan;
        set => _puan = Math.Clamp(value, 1.0, 10.0);
    }

    public string Aciklama { get; set; } = string.Empty;

    /// <summary>
    /// Etkinliğin afiş / poster görsel bağlantısı (Web API'den otomatik çekilir veya yerel afiş üretilir).
    /// </summary>
    public string AfisUrl { get; set; } = string.Empty;

    // Navigation property: Bir etkinliğin birden fazla seansı olabilir
    public List<Seans> Seanslar { get; set; } = new();

    /// <summary>
    /// Alt sınıfların zorunlu olarak tanımlayacağı etkinlik tipi adı ("Sinema Filmi" veya "Tiyatro Oyunu").
    /// </summary>
    public abstract string EtkinlikKategoriAdi { get; }

    /// <summary>
    /// Alt sınıfların kendi kurallarına göre ezeceği soyut fiyat hesaplama metodu (Polymorphism).
    /// </summary>
    public abstract decimal FiyatHesapla(BiletTipi biletTipi);

    public virtual string FiyatAciklamasiGetir(BiletTipi biletTipi)
    {
        decimal tutar = FiyatHesapla(biletTipi);
        return $"{EtkinlikKategoriAdi} ({biletTipi} Bilet): {tutar:C2}";
    }

    public override string OzetBilgiGetir()
    {
        return $"[{EtkinlikKategoriAdi}] {Baslik} ({Tur} - {SureDakika} dk) | Taban Fiyat: {TabanFiyat:C2}";
    }
}

/// <summary>
/// Etkinlik soyut sınıfından türeyen Sinema Filmi sınıfı.
/// </summary>
public class SinemaFilmi : Etkinlik
{
    public string Yonetmen { get; set; } = string.Empty;
    public bool Format3DMi { get; set; }
    public bool AltYaziliMi { get; set; }

    public override string EtkinlikKategoriAdi => "Sinema Filmi";

    /// <summary>
    /// Sinema bileti fiyat hesaplaması:
    /// 3D filmlerde +40 TL gözlük/projeksiyon farkı eklenir.
    /// Öğrenci %25 indirimli, VIP (Gold Class/Loca) %40 zamlıdır.
    /// </summary>
    public override decimal FiyatHesapla(BiletTipi biletTipi)
    {
        decimal fiyat = TabanFiyat + (Format3DMi ? 40m : 0m);

        fiyat = biletTipi switch
        {
            BiletTipi.Ogrenci => fiyat * 0.75m,
            BiletTipi.VIP => fiyat * 1.40m,
            _ => fiyat
        };

        return decimal.Round(fiyat, 2);
    }

    public override string OzetBilgiGetir()
    {
        string format = Format3DMi ? "3D" : "2D";
        string dil = AltYaziliMi ? "Altyazılı" : "Dublaj/Orijinal";
        return $"[Sinema - {format}] {Baslik} (Yön: {Yonetmen}, {dil}) - {TabanFiyat:C2}";
    }
}

/// <summary>
/// Etkinlik soyut sınıfından türeyen Tiyatro Oyunu sınıfı.
/// </summary>
public class TiyatroOyunu : Etkinlik
{
    private int _perdeSayisi = 2;

    public string Yazar { get; set; } = string.Empty;
    public string ToplulukAdi { get; set; } = "Şehir Tiyatroları";
    public bool MuzikalMi { get; set; }

    public int PerdeSayisi
    {
        get => _perdeSayisi;
        set
        {
            if (value < 1 || value > 5)
                throw new ArgumentOutOfRangeException(nameof(PerdeSayisi), "Perde sayısı 1 ile 5 arasında olmalıdır.");
            _perdeSayisi = value;
        }
    }

    public override string EtkinlikKategoriAdi => "Tiyatro Oyunu";

    /// <summary>
    /// Tiyatro bileti fiyat hesaplaması:
    /// Müzikal oyunlarda canlı orkestra farkı (+60 TL) uygulanır.
    /// Öğrenci %35 indirimli, VIP (Ön Protokol Sırası) %50 farkla satılır.
    /// </summary>
    public override decimal FiyatHesapla(BiletTipi biletTipi)
    {
        decimal fiyat = TabanFiyat + (MuzikalMi ? 60m : 0m);

        fiyat = biletTipi switch
        {
            BiletTipi.Ogrenci => fiyat * 0.65m,
            BiletTipi.VIP => fiyat * 1.50m,
            _ => fiyat
        };

        return decimal.Round(fiyat, 2);
    }

    public override string OzetBilgiGetir()
    {
        string tip = MuzikalMi ? "Müzikal" : $"{PerdeSayisi} Perde";
        return $"[Tiyatro - {tip}] {Baslik} (Yazar: {Yazar}, {ToplulukAdi}) - {TabanFiyat:C2}";
    }
}
