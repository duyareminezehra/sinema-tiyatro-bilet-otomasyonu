using Microsoft.EntityFrameworkCore;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Data;

/// <summary>
/// Uygulama ilk kez çalıştığında SQLite veritabanını oluşturur ve
/// sunum/demo için zengin başlangıç verilerini (Seed Data) ekler.
/// </summary>
public static class VeritabaniBaslatici
{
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

        if (db.Etkinlikler.Any())
            return;

        // 1. Örnek Sinema Filmleri
        var film1 = new SinemaFilmi
        {
            Baslik = "Dune: Çöl Gezegeni Bölüm İki",
            Tur = "Bilim Kurgu / Macera",
            SureDakika = 166,
            TabanFiyat = 180m,
            YasSiniri = 13,
            Puan = 8.8,
            Yonetmen = "Denis Villeneuve",
            Format3DMi = true,
            AltYaziliMi = true,
            Aciklama = "Paul Atreides, ailesini yok eden komploculara karşı Fremenlerle birleşerek destansı bir mücadeleye girişir."
        };

        var film2 = new SinemaFilmi
        {
            Baslik = "Oppenheimer",
            Tur = "Biyografi / Dram / Tarih",
            SureDakika = 180,
            TabanFiyat = 170m,
            YasSiniri = 15,
            Puan = 8.9,
            Yonetmen = "Christopher Nolan",
            Format3DMi = false,
            AltYaziliMi = true,
            Aciklama = "Manhattan Projesi kapsamında ilk nükleer silahın geliştirilmesinde J. Robert Oppenheimer'ın rolünü konu alır."
        };

        var film3 = new SinemaFilmi
        {
            Baslik = "Kuru Otlar Üstüne",
            Tur = "Dram / Sanat",
            SureDakika = 197,
            TabanFiyat = 150m,
            YasSiniri = 13,
            Puan = 8.1,
            Yonetmen = "Nuri Bilge Ceylan",
            Format3DMi = false,
            AltYaziliMi = false,
            Aciklama = "Doğu Anadolu'nun ücra bir kasabasında zorunlu hizmetini yapan genç resim öğretmeni Samet'in hikayesi."
        };

        var film4 = new SinemaFilmi
        {
            Baslik = "Ters Yüz 2 (Inside Out 2)",
            Tur = "Animasyon / Aile / Komedi",
            SureDakika = 96,
            TabanFiyat = 160m,
            YasSiniri = 0,
            Puan = 8.0,
            Yonetmen = "Kelsey Mann",
            Format3DMi = true,
            AltYaziliMi = false,
            Aciklama = "Ergenliğe adım atan Riley'nin zihnindeki merkeze Kaygı ve yeni duygular taşınır."
        };

        // 2. Örnek Tiyatro Oyunları
        var oyun1 = new TiyatroOyunu
        {
            Baslik = "Lüküs Hayat",
            Tur = "Müzikal / Komedi",
            SureDakika = 150,
            TabanFiyat = 220m,
            YasSiniri = 7,
            Puan = 9.2,
            Yazar = "Ekrem Reşit Rey & Cemal Reşit Rey",
            ToplulukAdi = "İstanbul Büyükşehir Belediyesi Şehir Tiyatroları",
            PerdeSayisi = 2,
            MuzikalMi = true,
            Aciklama = "Batılılaşma özentisi içindeki sosyete yaşamını mizahi ve müzikal bir dille eleştiren Türk tiyatro klasiği."
        };

        var oyun2 = new TiyatroOyunu
        {
            Baslik = "Hamlet",
            Tur = "Trajedi / Klasik",
            SureDakika = 140,
            TabanFiyat = 200m,
            YasSiniri = 13,
            Puan = 9.0,
            Yazar = "William Shakespeare",
            ToplulukAdi = "Devlet Tiyatroları",
            PerdeSayisi = 2,
            MuzikalMi = false,
            Aciklama = "Danimarka Prensi Hamlet'in kral olan amcasından babasının intikamını alma sürecindeki varoluşsal çatışması."
        };

        var oyun3 = new TiyatroOyunu
        {
            Baslik = "Keşanlı Ali Destanı",
            Tur = "Müzikal / Epik Tiyatro",
            SureDakika = 155,
            TabanFiyat = 210m,
            YasSiniri = 10,
            Puan = 9.1,
            Yazar = "Haldun Taner",
            ToplulukAdi = "Şehir Tiyatroları",
            PerdeSayisi = 2,
            MuzikalMi = true,
            Aciklama = "Sineklidağ gecekondusunda işlemediği bir cinayetten dolayı kahraman ilan edilen Keşanlı Ali'nin epik öyküsü."
        };

        var oyun4 = new TiyatroOyunu
        {
            Baslik = "Cimri (L'Avare)",
            Tur = "Komedi / Klasik",
            SureDakika = 120,
            TabanFiyat = 190m,
            YasSiniri = 7,
            Puan = 8.7,
            Yazar = "Molière",
            ToplulukAdi = "Oyun Atölyesi",
            PerdeSayisi = 2,
            MuzikalMi = false,
            Aciklama = "Parayı her şeyin üstünde tutan Harpagon'un trajikomik cimriliği ve ailesiyle yaşadığı çatışmalar."
        };

        db.Etkinlikler.AddRange(film1, film2, film3, film4, oyun1, oyun2, oyun3, oyun4);

        // 3. Örnek Salonlar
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
        db.SaveChanges();

        // 4. Örnek Seanslar
        var seans1 = new Seans { EtkinlikId = film1.Id, SalonId = salon1.Id, SeansTarihi = DateTime.Today, SeansSaati = "18:30" };
        var seans2 = new Seans { EtkinlikId = film2.Id, SalonId = salon2.Id, SeansTarihi = DateTime.Today, SeansSaati = "21:00" };
        var seans3 = new Seans { EtkinlikId = film4.Id, SalonId = salon1.Id, SeansTarihi = DateTime.Today.AddDays(1), SeansSaati = "15:00" };
        var seans4 = new Seans { EtkinlikId = oyun1.Id, SalonId = salon3.Id, SeansTarihi = DateTime.Today, SeansSaati = "20:00" };
        var seans5 = new Seans { EtkinlikId = oyun2.Id, SalonId = salon4.Id, SeansTarihi = DateTime.Today.AddDays(1), SeansSaati = "20:30" };
        var seans6 = new Seans { EtkinlikId = oyun3.Id, SalonId = salon3.Id, SeansTarihi = DateTime.Today.AddDays(2), SeansSaati = "19:30" };

        db.Seanslar.AddRange(seans1, seans2, seans3, seans4, seans5, seans6);

        // 5. Örnek Müşteriler
        var musteri1 = new Musteri { AdSoyad = "Zehra Duyar", Telefon = "0532 111 22 33", EPosta = "zehra@ornek.edu.tr", OgrenciMi = true, SadakatPuani = 120 };
        var musteri2 = new Musteri { AdSoyad = "Ahmet Yılmaz", Telefon = "0544 222 33 44", EPosta = "ahmet.yilmaz@mail.com", OgrenciMi = false, SadakatPuani = 80 };
        var musteri3 = new Musteri { AdSoyad = "Elif Kaya", Telefon = "0555 333 44 55", EPosta = "elif.kaya@ogrenci.edu.tr", OgrenciMi = true, SadakatPuani = 150 };

        db.Musteriler.AddRange(musteri1, musteri2, musteri3);
        db.SaveChanges();

        // 6. Örnek Bilet Satışları
        var bilet1 = new Bilet
        {
            SeansId = seans1.Id,
            MusteriId = musteri1.Id,
            KoltukNo = "B4",
            BiletTipi = BiletTipi.Ogrenci,
            OdenenTutar = film1.FiyatHesapla(BiletTipi.Ogrenci)
        };

        var bilet2 = new Bilet
        {
            SeansId = seans1.Id,
            MusteriId = musteri2.Id,
            KoltukNo = "B5",
            BiletTipi = BiletTipi.Tam,
            OdenenTutar = film1.FiyatHesapla(BiletTipi.Tam)
        };

        var bilet3 = new Bilet
        {
            SeansId = seans4.Id,
            MusteriId = musteri3.Id,
            KoltukNo = "A3",
            BiletTipi = BiletTipi.VIP,
            OdenenTutar = oyun1.FiyatHesapla(BiletTipi.VIP)
        };

        db.Biletler.AddRange(bilet1, bilet2, bilet3);
        db.SaveChanges();
    }
}
