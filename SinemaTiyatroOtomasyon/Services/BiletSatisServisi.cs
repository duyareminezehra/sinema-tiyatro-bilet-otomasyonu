using System.Text;
using Microsoft.EntityFrameworkCore;
using SinemaTiyatroOtomasyon.Data;
using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;
using SinemaTiyatroOtomasyon.Strategies;

namespace SinemaTiyatroOtomasyon.Services;

/// <summary>
/// Etkinlik, Salon, Seans, Müşteri ve Bilet satış süreçlerinin iş mantığını (Business Logic) yöneten servis.
/// </summary>
public class BiletSatisServisi
{
    private readonly GenericRepository<Etkinlik> _etkinlikRepo = new();
    private readonly GenericRepository<Salon> _salonRepo = new();
    private readonly GenericRepository<Musteri> _musteriRepo = new();

    // --- ETKİNLİK İŞLEMLERİ ---
    public List<Etkinlik> TumEtkinlikleriGetir() => _etkinlikRepo.TumunuGetir();
    public void EtkinlikEkle(Etkinlik etkinlik) => _etkinlikRepo.Ekle(etkinlik);
    public void EtkinlikGuncelle(Etkinlik etkinlik) => _etkinlikRepo.Guncelle(etkinlik);
    public void EtkinlikSil(int id) => _etkinlikRepo.Sil(id);

    // --- SALON İŞLEMLERİ ---
    public List<Salon> TumSalonlariGetir() => _salonRepo.TumunuGetir();
    public void SalonEkle(Salon salon) => _salonRepo.Ekle(salon);
    public void SalonGuncelle(Salon salon) => _salonRepo.Guncelle(salon);
    public void SalonSil(int id) => _salonRepo.Sil(id);

    // --- MÜŞTERİ İŞLEMLERİ ---
    public List<Musteri> TumMusterileriGetir() => _musteriRepo.TumunuGetir();
    public void MusteriEkle(Musteri musteri) => _musteriRepo.Ekle(musteri);
    public void MusteriGuncelle(Musteri musteri) => _musteriRepo.Guncelle(musteri);
    public void MusteriSil(int id) => _musteriRepo.Sil(id);

    /// <summary>
    /// Gişe ekranında tek adımda hızlı satış için: Girilen izleyici veritabanında varsa mevcut kaydı döndürür
    /// (sadakat puanının birikmesi için), yoksa yeni müşteri olarak otomatik kaydedip döndürür.
    /// </summary>
    public Musteri HizliMusteriBulVeyaOlustur(string adSoyad, string? telefon, bool ogrenciMi)
    {
        if (string.IsNullOrWhiteSpace(adSoyad) || adSoyad.Trim().Length < 3)
            throw new ArgumentException("Lütfen izleyicinin adını ve soyadını (en az 3 karakter) girin.");

        string temizAd = adSoyad.Trim();
        string temizTel = string.IsNullOrWhiteSpace(telefon) ? "Belirtilmedi" : telefon.Trim();

        using var db = new OtomasyonDbContext();
        var mevcut = db.Musteriler
            .AsEnumerable()
            .FirstOrDefault(m => string.Equals(m.AdSoyad, temizAd, StringComparison.OrdinalIgnoreCase));

        if (mevcut != null)
        {
            if (temizTel != "Belirtilmedi" && mevcut.Telefon == "Belirtilmedi")
            {
                mevcut.Telefon = temizTel;
                db.SaveChanges();
            }
            return mevcut;
        }

        var yeniMusteri = new Musteri
        {
            AdSoyad = temizAd,
            Telefon = temizTel,
            OgrenciMi = ogrenciMi,
            SadakatPuani = 0
        };

        db.Musteriler.Add(yeniMusteri);
        db.SaveChanges();
        return yeniMusteri;
    }

    // --- SEANS İŞLEMLERİ ---
    public List<Seans> TumSeanslariDetayliGetir()
    {
        using var db = new OtomasyonDbContext();
        return db.Seanslar
            .Include(s => s.Etkinlik)
            .Include(s => s.Salon)
            .Include(s => s.Biletler)
            .OrderBy(s => s.SeansTarihi)
            .ThenBy(s => s.SeansSaati)
            .ToList();
    }

    public void SeansEkle(int etkinlikId, int salonId, DateTime tarih, string saat)
    {
        if (string.IsNullOrWhiteSpace(saat))
            throw new ArgumentException("Seans saati boş olamaz (Örn: 20:00).");

        using var db = new OtomasyonDbContext();
        bool cakismaVarMi = db.Seanslar.Any(s =>
            s.SalonId == salonId &&
            s.SeansTarihi.Date == tarih.Date &&
            s.SeansSaati == saat.Trim());

        if (cakismaVarMi)
            throw new InvalidOperationException("Seçilen salonda aynı tarih ve saatte başka bir seans zaten mevcut!");

        var yeniSeans = new Seans
        {
            EtkinlikId = etkinlikId,
            SalonId = salonId,
            SeansTarihi = tarih.Date,
            SeansSaati = saat.Trim()
        };

        db.Seanslar.Add(yeniSeans);
        db.SaveChanges();
    }

    public void SeansSil(int seansId)
    {
        using var db = new OtomasyonDbContext();
        var seans = db.Seanslar.Find(seansId)
            ?? throw new KeyNotFoundException("Silinecek seans bulunamadı.");
        db.Seanslar.Remove(seans);
        db.SaveChanges();
    }

    // --- KOLTUK HARİTASI (Dictionary<string, Bilet?> kullanımı) ---
    /// <summary>
    /// Belirli bir seansın tüm koltuklarını ve doluluk durumunu Dictionary olarak döndürür.
    /// Anahtar: Koltuk Kodu (A1, B4 vb.), Değer: Satılmış aktif Bilet (boşsa null).
    /// </summary>
    public Dictionary<string, Bilet?> SeansKoltukHaritasiGetir(int seansId)
    {
        using var db = new OtomasyonDbContext();
        var seans = db.Seanslar
            .Include(s => s.Salon)
            .Include(s => s.Biletler)
                .ThenInclude(b => b.Musteri)
            .FirstOrDefault(s => s.Id == seansId)
            ?? throw new KeyNotFoundException("Seans bulunamadı.");

        var salon = seans.Salon
            ?? throw new InvalidOperationException("Seansa ait salon bilgisi eksik.");

        var koltukSozlugu = new Dictionary<string, Bilet?>(StringComparer.OrdinalIgnoreCase);
        foreach (string koltukKodu in salon.TumKoltukKodlariniUret())
        {
            koltukSozlugu[koltukKodu] = null;
        }

        foreach (var bilet in seans.Biletler.Where(b => !b.IptalEdildiMi))
        {
            koltukSozlugu[bilet.KoltukNo] = bilet;
        }

        return koltukSozlugu;
    }

    // --- BİLET SATIŞ VE İPTAL İŞLEMLERİ ---
    public Bilet BiletSat(int seansId, int musteriId, string koltukNo, BiletTipi biletTipi, IIndirimStratejisi? indirimStratejisi = null)
    {
        using var db = new OtomasyonDbContext();
        var seans = db.Seanslar
            .Include(s => s.Etkinlik)
            .Include(s => s.Salon)
            .Include(s => s.Biletler)
            .FirstOrDefault(s => s.Id == seansId)
            ?? throw new KeyNotFoundException("Seçilen seans bulunamadı.");

        var musteri = db.Musteriler.Find(musteriId)
            ?? throw new KeyNotFoundException("Seçilen müşteri bulunamadı.");

        string temizKoltuk = koltukNo.Trim().ToUpperInvariant();

        bool koltukDoluMu = seans.Biletler.Any(b =>
            !b.IptalEdildiMi &&
            string.Equals(b.KoltukNo, temizKoltuk, StringComparison.OrdinalIgnoreCase));

        if (koltukDoluMu)
            throw new InvalidOperationException($"{temizKoltuk} numaralı koltuk bu seans için zaten satılmış!");

        // 1. Çok biçimlilik (Polymorphism): Etkinlik SinemaFilmi veya TiyatroOyunu olmasına göre kendi FiyatHesapla metodunu çalıştırır
        decimal bazTutar = seans.Etkinlik!.FiyatHesapla(biletTipi);

        // 2. Strategy Tasarım Deseni: Seçilen kampanya/indirim stratejisi üzerinden son fiyatı hesapla
        var indirimYoneticisi = new IndirimYoneticisi(indirimStratejisi);
        var indirimSonucu = indirimYoneticisi.Hesapla(bazTutar, seans, musteri, biletTipi);

        var yeniBilet = new Bilet
        {
            SeansId = seansId,
            MusteriId = musteriId,
            KoltukNo = temizKoltuk,
            BiletTipi = biletTipi,
            OdenenTutar = indirimSonucu.SonTutar,
            UygulananKampanya = indirimSonucu.UygulananKampanya,
            IndirimTutari = indirimSonucu.IndirimTutari,
            SatisTarihi = DateTime.Now
        };

        // Müşteriye sadakat puanı ekle
        musteri.SadakatPuani += 15;

        db.Biletler.Add(yeniBilet);
        db.SaveChanges();

        return yeniBilet;
    }

    public void BiletIptalEt(int biletId)
    {
        using var db = new OtomasyonDbContext();
        var bilet = db.Biletler.Find(biletId)
            ?? throw new KeyNotFoundException("İptal edilecek bilet bulunamadı.");

        if (bilet.IptalEdildiMi)
            throw new InvalidOperationException("Bu bilet zaten iptal edilmiş.");

        bilet.IptalEdildiMi = true;
        db.SaveChanges();
    }

    public List<Bilet> TumBiletleriDetayliGetir()
    {
        using var db = new OtomasyonDbContext();
        return db.Biletler
            .Include(b => b.Musteri)
            .Include(b => b.Seans)
                .ThenInclude(s => s!.Etkinlik)
            .Include(b => b.Seans)
                .ThenInclude(s => s!.Salon)
            .OrderByDescending(b => b.SatisTarihi)
            .ToList();
    }

    // --- RAPORLAMA VE DIŞA AKTARMA (CSV) ---
    public string SatisRaporuCsvOlustur()
    {
        var biletler = TumBiletleriDetayliGetir();
        var sb = new StringBuilder();
        sb.AppendLine("BiletKodu;Etkinlik;Kategori;Salon;Tarih;Saat;Koltuk;Musteri;BiletTipi;Kampanya;Indirim;Tutar;Durum");

        foreach (var b in biletler)
        {
            string etkinlikAdi = b.Seans?.Etkinlik?.Baslik ?? "-";
            string kategori = b.Seans?.Etkinlik?.EtkinlikKategoriAdi ?? "-";
            string salonAdi = b.Seans?.Salon?.SalonAdi ?? "-";
            string tarih = b.Seans?.SeansTarihi.ToString("dd.MM.yyyy") ?? "-";
            string saat = b.Seans?.SeansSaati ?? "-";
            string musteriAdi = b.Musteri?.AdSoyad ?? "-";
            string durum = b.IptalEdildiMi ? "IPTAL" : "AKTIF";

            sb.AppendLine($"{b.BiletKodu};{etkinlikAdi};{kategori};{salonAdi};{tarih};{saat};{b.KoltukNo};{musteriAdi};{b.BiletTipi};{b.UygulananKampanya};{b.IndirimTutari:F2};{b.OdenenTutar:F2};{durum}");
        }

        return sb.ToString();
    }
}
