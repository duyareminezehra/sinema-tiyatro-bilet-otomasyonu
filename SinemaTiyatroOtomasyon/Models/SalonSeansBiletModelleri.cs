namespace SinemaTiyatroOtomasyon.Models;

/// <summary>
/// Gösterimlerin yapıldığı sinema salonlarını ve tiyatro sahnelerini temsil eder.
/// </summary>
public class Salon : BaseEntity
{
    private string _salonAdi = string.Empty;
    private int _siraSayisi = 5;
    private int _siraBasiKoltuk = 8;

    public string SalonAdi
    {
        get => _salonAdi;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Salon adı boş olamaz.");
            _salonAdi = value.Trim();
        }
    }

    public string SalonTipi { get; set; } = "Sinema Salonu"; // Sinema Salonu, Tiyatro Sahnesi, IMAX, Oda Tiyatrosu

    public int SiraSayisi
    {
        get => _siraSayisi;
        set
        {
            if (value < 2 || value > 20)
                throw new ArgumentOutOfRangeException(nameof(SiraSayisi), "Sıra sayısı 2 ile 20 arasında olmalıdır.");
            _siraSayisi = value;
        }
    }

    public int SiraBasiKoltuk
    {
        get => _siraBasiKoltuk;
        set
        {
            if (value < 2 || value > 25)
                throw new ArgumentOutOfRangeException(nameof(SiraBasiKoltuk), "Sıra başı koltuk sayısı 2 ile 25 arasında olmalıdır.");
            _siraBasiKoltuk = value;
        }
    }

    public bool KlimaVeAkustikTamMi { get; set; } = true;

    /// <summary>
    /// Sıra sayısı ve sıra başı koltuk sayısından otomatik hesaplanan toplam kapasite.
    /// </summary>
    public int ToplamKapasite => SiraSayisi * SiraBasiKoltuk;

    public List<Seans> Seanslar { get; set; } = new();

    /// <summary>
    /// Salondaki tüm koltuk kodlarını (A1, A2 ... E8) liste olarak üretir.
    /// </summary>
    public List<string> TumKoltukKodlariniUret()
    {
        var koltuklar = new List<string>(ToplamKapasite);
        for (int sira = 0; sira < SiraSayisi; sira++)
        {
            char siraHarfi = (char)('A' + sira);
            for (int no = 1; no <= SiraBasiKoltuk; no++)
            {
                koltuklar.Add($"{siraHarfi}{no}");
            }
        }
        return koltuklar;
    }

    public override string OzetBilgiGetir()
    {
        return $"{SalonAdi} ({SalonTipi}) - Kapasite: {ToplamKapasite} Koltuk ({SiraSayisi}x{SiraBasiKoltuk})";
    }
}

/// <summary>
/// Bir etkinliğin belirli bir salonda ve tarih/saatteki gösterimini temsil eder.
/// </summary>
public class Seans : BaseEntity
{
    public int EtkinlikId { get; set; }
    public Etkinlik? Etkinlik { get; set; }

    public int SalonId { get; set; }
    public Salon? Salon { get; set; }

    public DateTime SeansTarihi { get; set; } = DateTime.Today;
    public string SeansSaati { get; set; } = "20:00";

    public List<Bilet> Biletler { get; set; } = new();

    public string SeansEtiketi =>
        $"{Etkinlik?.Baslik ?? "Etkinlik"} | {Salon?.SalonAdi ?? "Salon"} | {SeansTarihi:dd.MM.yyyy} {SeansSaati}";

    public override string OzetBilgiGetir() => SeansEtiketi;
}

/// <summary>
/// Bilet satın alan izleyici / müşteri bilgilerini kapsüller.
/// </summary>
public class Musteri : BaseEntity
{
    private string _adSoyad = string.Empty;
    private string _telefon = string.Empty;

    public string AdSoyad
    {
        get => _adSoyad;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < 3)
                throw new ArgumentException("Müşteri adı ve soyadı en az 3 karakter olmalıdır.");
            _adSoyad = value.Trim();
        }
    }

    public string Telefon
    {
        get => _telefon;
        set => _telefon = string.IsNullOrWhiteSpace(value) ? "Belirtilmedi" : value.Trim();
    }

    public string EPosta { get; set; } = string.Empty;
    public bool OgrenciMi { get; set; }
    public int SadakatPuani { get; set; } = 0;

    public List<Bilet> Biletler { get; set; } = new();

    public override string OzetBilgiGetir()
    {
        string tip = OgrenciMi ? "Öğrenci" : "Tam";
        return $"{AdSoyad} ({tip}) - Tel: {Telefon} - Puan: {SadakatPuani}";
    }
}

/// <summary>
/// Bir seans ve müşteri için kesilen koltuklu bileti temsil eder.
/// </summary>
public class Bilet : BaseEntity
{
    private string _koltukNo = string.Empty;
    private decimal _odenenTutar;

    public string BiletKodu { get; set; } = $"BLT-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

    public int SeansId { get; set; }
    public Seans? Seans { get; set; }

    public int MusteriId { get; set; }
    public Musteri? Musteri { get; set; }

    public string KoltukNo
    {
        get => _koltukNo;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Koltuk numarası seçilmelidir.");
            _koltukNo = value.Trim().ToUpperInvariant();
        }
    }

    public BiletTipi BiletTipi { get; set; } = BiletTipi.Tam;

    public decimal OdenenTutar
    {
        get => _odenenTutar;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(OdenenTutar), "Bilet tutarı negatif olamaz.");
            _odenenTutar = decimal.Round(value, 2);
        }
    }

    public DateTime SatisTarihi { get; set; } = DateTime.Now;
    public bool IptalEdildiMi { get; set; } = false;
    public string UygulananKampanya { get; set; } = "Standart Tarife";
    public decimal IndirimTutari { get; set; } = 0m;

    public override string OzetBilgiGetir()
    {
        string durum = IptalEdildiMi ? " [İPTAL]" : "";
        return $"{BiletKodu}{durum} | Koltuk: {KoltukNo} | {BiletTipi} | {OdenenTutar:C2} ({UygulananKampanya})";
    }
}
