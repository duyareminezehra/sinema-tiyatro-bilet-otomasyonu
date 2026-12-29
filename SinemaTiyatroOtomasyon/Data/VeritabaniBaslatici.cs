using Microsoft.EntityFrameworkCore;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Data;

/// <summary>
/// Uygulama ilk kez çalıştığında SQLite veritabanını, salonları/sahneleri ve örnek izleyicileri hazırlar.
/// Hem sinema filmleri hem de tiyatro oyunları sabit kodlanmak yerine uygulama açılışında
/// canlı internet akışından (CanliVizyonuVeritabaninaSenkronizeEtAsync) otomatik çekilir.
/// </summary>
public static class VeritabaniBaslatici
{
    private static readonly string[] EskiSabitEtkinlikBasliklari =
    {
        "Dune: Çöl Gezegeni Bölüm İki",
        "Oppenheimer",
        "Kuru Otlar Üstüne",
        "Ters Yüz 2 (Inside Out 2)",
        "Lüküs Hayat",
        "Hamlet",
        "Keşanlı Ali Destanı",
        "Cimri (L'Avare)"
    };

    public static void VeritabaniniHazirla()
    {
        using var db = new OtomasyonDbContext();
        db.Database.EnsureCreated();

        // Eski veritabanı dosyası varsa yeni sütunları güvenli şekilde ekle
        string[] migrationSqlListesi =
        {
            "ALTER TABLE Etkinlikler ADD COLUMN AfisUrl TEXT NOT NULL DEFAULT '';",
            "ALTER TABLE Biletler ADD COLUMN UygulananKampanya TEXT NOT NULL DEFAULT 'Standart Tarife';",
            "ALTER TABLE Biletler ADD COLUMN IndirimTutari TEXT NOT NULL DEFAULT '0';"
        };

        foreach (string sql in migrationSqlListesi)
        {
            try
            {
                db.Database.ExecuteSqlRaw(sql);
            }
            catch
            {
                // Sütun zaten mevcutsa yoksay
            }
        }

        // Eski sabit örnek sinema filmleri ve tiyatro oyunları veritabanında kaldıysa temizle
        var kaldirilacakEskiler = db.Etkinlikler
            .Where(e => EskiSabitEtkinlikBasliklari.Contains(e.Baslik))
            .ToList();

        if (kaldirilacakEskiler.Count > 0)
        {
            db.Etkinlikler.RemoveRange(kaldirilacakEskiler);
            db.SaveChanges();
        }

        if (db.Salonlar.Any())
            return;

        // 1. Sinema Salonları ve Tiyatro Sahneleri
        var salon1 = new Salon
        {
            SalonAdi = "Salon 1 - IMAX Laser",
            SalonTipi = "IMAX Sinema Salonu",
            SiraSayisi = 5,
            SiraBasiKoltuk = 8
        };

        var salon2 = new Salon
        {
            SalonAdi = "Salon 2 - Gold Class Sinema",
            SalonTipi = "Sinema Salonu",
            SiraSayisi = 4,
            SiraBasiKoltuk = 6
        };

        var salon3 = new Salon
        {
            SalonAdi = "Muhsin Ertuğrul Büyük Sahne",
            SalonTipi = "Tiyatro Sahnesi",
            SiraSayisi = 6,
            SiraBasiKoltuk = 8
        };

        var salon4 = new Salon
        {
            SalonAdi = "Haldun Taner Oda Sahnesi",
            SalonTipi = "Oda Tiyatrosu",
            SiraSayisi = 4,
            SiraBasiKoltuk = 7
        };

        db.Salonlar.AddRange(salon1, salon2, salon3, salon4);

        // 2. Örnek Kayıtlı Üyeler (Sadakat İndirimi testi için)
        var musteri1 = new Musteri { AdSoyad = "Emine Zehra DUYAR", Telefon = "0532 111 22 33", EPosta = "zehra@ornek.edu.tr", OgrenciMi = true, SadakatPuani = 120 };
        var musteri2 = new Musteri { AdSoyad = "Ahmet Yılmaz", Telefon = "0544 222 33 44", EPosta = "ahmet.yilmaz@mail.com", OgrenciMi = false, SadakatPuani = 80 };
        var musteri3 = new Musteri { AdSoyad = "Elif Kaya", Telefon = "0555 333 44 55", EPosta = "elif.kaya@ogrenci.edu.tr", OgrenciMi = true, SadakatPuani = 150 };

        db.Musteriler.AddRange(musteri1, musteri2, musteri3);
        db.SaveChanges();
    }
}
