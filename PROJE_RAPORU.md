# NESNE TABANLI PROGRAMLAMA DÖNEM PROJESİ RAPORU

---

## 1. KAPAK

| Bilgi | Detay |
| :--- | :--- |
| **Ders Adı** | Nesne Tabanlı Programlama (2. Sınıf) |
| **Proje Adı** | **CINE & STAGE PRO — Sinema ve Tiyatro Satış Bileti Otomasyonu** |
| **Öğrenci Adı Soyadı** | Emine Zehra DUYAR |
| **Öğrenci Numarası** | 250541027 |
| **Proje Türü** | Bireysel Dönem Projesi |
| **Geliştirme Ortamı** | Visual Studio 2026, C# (.NET 10 Windows Forms), DevExpress 26.2 |
| **GitHub Deposu** | https://github.com/duyareminezehra/sinema-tiyatro-bilet-otomasyonu |
| **Tarih** | Aralık 2026 |

---

## 2. ÖZET VE PROJENİN AMACI

Bu projenin temel amacı, dönem boyunca öğrenilen Nesne Tabanlı Programlama (OOP) kavramlarını (soyut sınıflar, kalıtım, çok biçimlilik, kapsülleme, arayüzler, generic yapılar, tasarım desenleri ve katmanlı mimari) gerçek hayat senaryosuna uygun, veritabanı destekli ve modern arayüzlü çalışan bir masaüstü otomasyon uygulamasında bir araya getirmektir.

**CINE & STAGE PRO**, hem sinema salonlarını hem de tiyatro sahnelerini tek bir çatı altında yönetebilen kapsamlı bir bilet satış ve gişe otomasyonudur. Uygulama ile:
* Sinema filmleri (3D, altyazı, yönetmen) ve tiyatro oyunları (perde sayısı, müzikal, yazar, topluluk) ayrı alt sınıflar olarak yönetilebilir,
* Apple iTunes Türkiye Sinema Katalog Web API'sinden gerçek filmlerin bilgileri ve orijinal afişleri internetten canlı çekilebilir,
* Salon kapasitelerine göre dinamik koltuk haritası (`A1, A2...`) üzerinden görsel koltuk seçimi yapılabilir,
* **Strategy Tasarım Deseni** ile 6 farklı kampanya/indirim kuralı (Halk Günü, Gündüz Matine, Sadakat Üyesi, Tiyatro Sever, VIP Kulüp ve Otomatik En Avantajlı Kampanya) uygulanabilir,
* Satılan biletler **DevExpress GridControl** ile filtrelenip Excel/PDF olarak dışa aktarılabilir, QR kodlu VIP bilet çıktısı alınabilir,
* **DevExpress ChartControl** ile anlık gişe cirosu ve salon doluluk oranları grafiksel olarak izlenebilir,
* **Hibrit Yapay Zeka Kültür-Sanat Asistanı** ile izleyicinin ruh haline ve bütçesine göre doğal dilde film/oyun önerisi ve seans doluluk tahmini üretilebilir.

---

## 3. KULLANILAN TEKNOLOJİLER

* **Programlama Dili ve Platform:** C# / .NET 10 (`net10.0-windows`) — Windows Forms Masaüstü Uygulaması
* **Geliştirme Ortamı (IDE):** Visual Studio 2026
* **Arayüz Bileşenleri (Zorunlu):** **DevExpress 26.2** (`DevExpress.Win`, `DevExpress.Win.BonusSkins`, `DevExpress.Win.Charts`, `DevExpress.Win.Reporting`)
  * Kullanılan başlıca kontroller: `FluentDesignForm`, `XtraForm`, `AccordionControl`, `NavigationFrame`, `GridControl / GridView`, `ChartControl`, `ProgressBarControl`, `XtraTabControl`, `XtraReport`, `XRBarCode`, `SimpleButton`, `ComboBoxEdit`, `TextEdit`, `SpinEdit`, `DateEdit`, `CheckEdit`, `MemoEdit`, `PanelControl`, `XtraMessageBox` ve **WXI Darkness** teması.
* **Veritabanı ve ORM (Access Hariç):** **SQLite** + **Entity Framework Core (`Microsoft.EntityFrameworkCore.Sqlite`)** — Kurulum gerektirmeyen, taşınabilir ilişkisel veritabanı.
* **Yapay Zeka Entegrasyonu (Zorunlu):** **Hibrit AI Mimarisi**
  * *Bulut LLM:* `HttpClient` üzerinden **Google Gemini API (`gemini-2.5-flash`)** entegrasyonu (`GEMINI_API_KEY` ortam değişkeni veya `.gitignore` ile korunan `appsettings.secret.json` üzerinden güvenli anahtar okuma).
  * *Yerel Akıllı Motor:* İnternet veya API anahtarı bulunmadığında devreye giren doğal dil anahtar kelime analizi, çok kriterli skorlama ve seans doluluk tahmin algoritması.
* **Dış Veri Servisi (Web API):** Apple iTunes Türkiye Sinema Katalog API (`HttpClient` + `System.Text.Json`) ile canlı film verisi ve yüksek çözünürlüklü afiş indirme/önbellekleme.
* **Sürüm Kontrolü (Zorunlu):** **Git & GitHub** (süreç boyunca farklı tarihlere yayılan 16+ modüler commit ve `.gitignore` ile gizli anahtar koruması).

---

## 4. VERİTABANI TASARIMI (TABLOLAR, İLİŞKİLER VE ER ŞEMASI)

Veritabanı **Entity Framework Core Code-First** yaklaşımı ile tasarlanmış ve 5 ana tablo (TPH kalıtım modeli ile birlikte) ilişkilendirilmiştir.

### 4.1. Varlık-İlişki (ER) Şeması

```mermaid
erDiagram
    ETKINLIKLER ||--o{ SEANSLAR : "sahiptir (1:N)"
    SALONLAR ||--o{ SEANSLAR : "ev sahipligi yapar (1:N)"
    SEANSLAR ||--o{ BILETLER : "icinde satilir (1:N)"
    MUSTERILER ||--o{ BILETLER : "satin alir (1:N)"

    ETKINLIKLER {
        int Id PK
        string EtkinlikTipi "Sinema | Tiyatro (Discriminator)"
        string Baslik
        string Tur
        int SureDakika
        decimal TabanFiyat
        int YasSiniri
        double Puan
        string Aciklama
        string AfisUrl
        string Yonetmen "SinemaFilmi"
        bool Format3DMi "SinemaFilmi"
        bool AltYaziliMi "SinemaFilmi"
        string Yazar "TiyatroOyunu"
        string ToplulukAdi "TiyatroOyunu"
        int PerdeSayisi "TiyatroOyunu"
        bool MuzikalMi "TiyatroOyunu"
    }

    SALONLAR {
        int Id PK
        string SalonAdi
        string SalonTipi
        int SiraSayisi
        int SiraBasiKoltuk
        bool KlimaVeAkustikTamMi
    }

    SEANSLAR {
        int Id PK
        int EtkinlikId FK
        int SalonId FK
        datetime SeansTarihi
        string SeansSaati
    }

    MUSTERILER {
        int Id PK
        string AdSoyad
        string Telefon
        string EPosta
        bool OgrenciMi
        int SadakatPuani
    }

    BILETLER {
        int Id PK
        string BiletKodu
        int SeansId FK
        int MusteriId FK
        string KoltukNo
        int BiletTipi "Tam | Ogrenci | VIP"
        decimal OdenenTutar
        string UygulananKampanya
        decimal IndirimTutari
        datetime SatisTarihi
        bool IptalEdildiMi
    }
```

### 4.2. Tablo ve İlişki Özeti
* **`Etkinlikler` (TPH Kalıtım Tablosu):** `Etkinlik` soyut sınıfından türeyen `SinemaFilmi` ve `TiyatroOyunu` nesneleri `EtkinlikTipi` ayırıcı sütunuyla saklanır.
* **`Salonlar` → `Seanslar` (1:N):** Bir salonda farklı tarih ve saatlerde birden fazla seans açılabilir (`DeleteBehavior.Restrict` ile aktif seansı olan salonun yanlışlıkla silinmesi önlenir).
* **`Etkinlikler` → `Seanslar` (1:N):** Bir film veya tiyatro oyunu birden çok seansta gösterilebilir (`DeleteBehavior.Cascade`).
* **`Seanslar` → `Biletler` (1:N) ve `Musteriler` → `Biletler` (1:N):** Kesilen her bilet bir seansa ve bir müşteriye bağlıdır; aynı seansta aynı koltuğun iki kez satılması iş katmanında engellenir.

---

## 5. SINIF YAPISI VE MİMARİ (UML VE OOP KAVRAMLARI)

Uygulama sorumlulukların ayrılması ilkesine göre katmanlı klasör yapısında geliştirilmiştir:
* `Models/` — Veritabanı varlıkları ve OOP alan modelleri
* `Interfaces/` — Katmanlar arası soyut sözleşmeler
* `Strategies/` — Strategy Tasarım Deseni kampanya sınıfları
* `Data/` — `OtomasyonDbContext` ve `VeritabaniBaslatici`
* `Services/` — `GenericRepository<T>`, `BiletSatisServisi`, `VizyonKatalogApiServisi`
* `AI/` — `YapayZekaAsistanServisi`
* `Forms/` & `Reports/` — DevExpress `FluentDesignForm`, modal `XtraForm` pencereleri, `BiletOnizlemeForm` ve `BiletXtraReport`

### 5.1. UML Sınıf Diyagramı

```mermaid
classDiagram
    class BaseEntity {
        <<abstract>>
        +int Id
        +DateTime OlusturulmaTarihi
        +bool AktifMi
        +virtual OzetBilgiGetir() string
    }

    class IFiyatHesaplanabilir {
        <<interface>>
        +FiyatHesapla(BiletTipi) decimal
        +FiyatAciklamasiGetir(BiletTipi) string
    }

    class Etkinlik {
        <<abstract>>
        +string Baslik
        +string Tur
        +int SureDakika
        +decimal TabanFiyat
        +double Puan
        +string AfisUrl
        +abstract EtkinlikKategoriAdi string
        +abstract FiyatHesapla(BiletTipi) decimal
    }

    class SinemaFilmi {
        +string Yonetmen
        +bool Format3DMi
        +bool AltYaziliMi
        +override FiyatHesapla(BiletTipi) decimal
    }

    class TiyatroOyunu {
        +string Yazar
        +string ToplulukAdi
        +int PerdeSayisi
        +bool MuzikalMi
        +override FiyatHesapla(BiletTipi) decimal
    }

    class IRepository~T~ {
        <<interface>>
        +TumunuGetir() List~T~
        +IdIleGetir(int) T
        +Ekle(T)
        +Guncelle(T)
        +Sil(int)
    }

    class GenericRepository~T~ {
        +TumunuGetir() List~T~
        +Ekle(T)
        +Guncelle(T)
        +Sil(int)
    }

    class IIndirimStratejisi {
        <<interface>>
        +string KampanyaAdi
        +UygulanabilirMi(Seans, Musteri, BiletTipi) bool
        +IndirimliFiyatHesapla(decimal, Seans, Musteri, BiletTipi) decimal
    }

    class IndirimYoneticisi {
        -IIndirimStratejisi _aktifStrateji
        +StratejiBelirle(IIndirimStratejisi)
        +Hesapla(...) IndirimSonucu
    }

    BaseEntity <|-- Etkinlik
    IFiyatHesaplanabilir <|.. Etkinlik
    Etkinlik <|-- SinemaFilmi
    Etkinlik <|-- TiyatroOyunu
    IRepository~T~ <|.. GenericRepository~T~
    IndirimYoneticisi --> IIndirimStratejisi
```

### 5.2. Kullanılan OOP Kavramları ve Kod Karşılıkları

1. **Soyut Sınıflar (`abstract class`):** `BaseEntity` tüm varlıkların ortak özelliklerini (`Id`, `OlusturulmaTarihi`) taşır. `Etkinlik` soyut sınıfı ise `SinemaFilmi` ve `TiyatroOyunu` için ortak şablonu belirler; doğrudan örneklenemez.
2. **Kalıtım (`Inheritance`):** `SinemaFilmi` ve `TiyatroOyunu` sınıfları `Etkinlik` sınıfından; `Salon`, `Seans`, `Musteri` ve `Bilet` sınıfları ise `BaseEntity` sınıfından miras alır.
3. **Çok Biçimlilik (`Polymorphism`):** `Etkinlik.FiyatHesapla(BiletTipi)` soyut metodu alt sınıflarda farklı kurallarla ezilir (`override`). `SinemaFilmi` 3D farkı (+40 ₺) ve %25 öğrenci indirimi uygularken, `TiyatroOyunu` müzikal orkestra farkı (+60 ₺) ve %35 öğrenci indirimi uygular. Gişe servisi nesnenin gerçek tipini `if` ile kontrol etmeden `seans.Etkinlik.FiyatHesapla(biletTipi)` çağrısıyla çok biçimli çalışır.
4. **Kapsülleme (`Encapsulation`):** `Baslik`, `SureDakika`, `TabanFiyat`, `SiraSayisi`, `AdSoyad`, `KoltukNo` ve `OdenenTutar` gibi özellikler özel alanlarla (`_baslik`, `_tabanFiyat` vb.) gizlenmiş, setter bloklarında geçersiz değerlere karşı doğrulama (`ArgumentException`, `ArgumentOutOfRangeException`) eklenmiştir.
5. **Arayüzler (`interface`) ve Strategy Tasarım Deseni:** `IFiyatHesaplanabilir`, `IRepository<T>`, `IYapayZekaAsistani`, `IVizyonKatalogServisi` ve `IIndirimStratejisi` arayüzleri tanımlanmıştır. Kampanya kuralları (`HalkGunuIndirimi`, `MatineIndirimi`, `SadakatPuaniIndirimi`, `TiyatroSeverKampanyasi`, `VipOzelIndirimi`, `OtomatikEnIyiKampanyaStratejisi`) Açık/Kapalı (Open-Closed) ilkesine uygun olarak `IndirimYoneticisi` bağlamı üzerinden çalıştırılır.
6. **Generic Yapılar ve Koleksiyonlar:** `GenericRepository<T> where T : BaseEntity` sınıfı tüm tablolar için tip güvenli CRUD sağlar. Salon koltuk doluluk haritası `Dictionary<string, Bilet?>`, listeler ve raporlar `List<T>` ile yönetilir.
7. **İstisna Yönetimi (`try / catch`):** Çifte koltuk satışı, aynı salon/saat çakışması, ağ/API erişim sorunları ve form doğrulama hataları `try/catch` bloklarıyla yakalanıp kullanıcıya `XtraMessageBox` üzerinden anlaşılır Türkçe uyarılarla bildirilir.

---

## 6. EKRAN GÖRÜNTÜLERİ İLE UYGULAMANIN TANITIMI

*(Not: Raporu Word/PDF'e dönüştürürken aşağıdaki her başlığın altına çalışan uygulamadan alacağınız ekran görüntülerini ekleyiniz.)*

### 6.1. Genel Bakış (Dashboard) ve Canlı Grafikler
`[Ekran Görüntüsü 1: Genel Bakış sayfası — 4 KPI kartı, DevExpress ChartControl sütun/halka grafikleri ve ProgressBarControl salon doluluk barları]`
*Uygulama açılışında toplam eser sayısı, aktif seans, satılan bilet ve toplam ciro KPI kartları ile DevExpress `ChartControl` grafikleri canlı olarak güncellenir.*

### 6.2. Gişe, İnteraktif Koltuk Sahnesi ve Canlı Bilet Fişi
`[Ekran Görüntüsü 2: Bilet Satışı sayfası — Kavisli sinema perdesi, VIP/Boş/Seçili/Dolu koltuk matrisi, Strategy kampanya seçimi ve barkodlu görsel bilet fişi]`
*Seçilen seansa göre salonun koltuk matrisi dinamik üretilir. Sağdaki bilet fişi, seçili koltuk ve kampanya indirimine göre (üstü çizili baz fiyat + indirimli tutar) anlık çizilir.*

### 6.3. VIP Bilet Önizleme, Yazdırma / PDF ve PNG Çıktısı
`[Ekran Görüntüsü 3: BiletOnizlemeForm — QR matris kodlu, filigransız VIP Sinema/Tiyatro bilet çıktısı]`
*Bilet kesildikten sonra veya Satılan Biletler sayfasından yüksek çözünürlüklü VIP bilet önizlenebilir, PDF/yazıcı çıktısı alınabilir veya `.PNG` olarak kaydedilebilir.*

### 6.4. Satılan Biletler ve DevExpress GridControl Raporlama
`[Ekran Görüntüsü 4: Satılan Biletler sayfası — DevExpress GridControl arama, gruplama, alt toplam ve Excel/PDF dışa aktarma butonları]`
*Tüm gişe hareketleri DevExpress `GridControl` içinde listelenir; alt kısımda toplam bilet sayısı ve toplam ciro otomatik hesaplanır, tek tıkla `.xlsx` veya `.pdf` raporu üretilir.*

### 6.5. Vizyon & Sahne Afiş Galerisi ve İnternetten Canlı Film Çekme
`[Ekran Görüntüsü 5: Vizyon & Afiş Vitrini sayfası ve InternetFilmCekForm penceresi]`
*Filmler ve tiyatro oyunları büyük poster kartları halinde sergilenir. İnternetten Film Çek penceresiyle iTunes Türkiye API'sinden gerçek filmler orijinal posterleriyle tek tıkla veritabanına eklenir.*

### 6.6. Salon, Seans & İzleyici Yönetimi ve Yapay Zeka Asistanı
`[Ekran Görüntüsü 6: XtraTabControl yönetim sekmeleri ve Yapay Zeka Kültür-Sanat Asistanı öneri çıktısı]`
*Salon/Seans/İzleyici kayıtları geniş sekmelerde yönetilir. Yapay Zeka Asistanı doğal dilde gelen izleyici isteklerini analiz ederek eşleşme skorlu eser önerileri ve gişe doluluk raporları üretir.*

---

## 7. KARŞILAŞILAN ZORLUKLAR VE ÇÖZÜMLER

1. **DevExpress 26.2 Hedef Çerçeve (Target Framework) Uyumu:**
   * *Zorluk:* Proje ilk aşamada `.NET 8` (`net8.0-windows`) olarak başlatılmıştı; ancak DevExpress 26.2.3 paketleri `.NET 10` (`net10.0-windows`) hedefini gerektirdi ve yerel offline NuGet kaynağı varsayılan olarak tanımlı değildi.
   * *Çözüm:* Proje hedefi `net10.0-windows` sürümüne yükseltildi, çözüm dizinine `nuget.config` eklenerek yerel DevExpress 26.2 offline paket kaynağı bağlandı ve tüm paketler sorunsuz geri yüklendi.
2. **Mevcut SQLite Veritabanında Şema Güncellemeleri:**
   * *Zorluk:* Geliştirme sürecinde `AfisUrl`, `UygulananKampanya` ve `IndirimTutari` sütunları modellere sonradan eklendiğinde, `EnsureCreated()` mevcut `.db` dosyasına yeni sütun eklemediği için sorgu hatası riski oluştu.
   * *Çözüm:* `VeritabaniBaslatici` sınıfına güvenli `try/catch` korumalı `ALTER TABLE` geçiş sorguları eklendi; böylece eski veriler kaybolmadan yeni sütunlar otomatik eklendi.
3. **Arayüz Karmaşıklığı ve DevExpress Tema Uyumu:**
   * *Zorluk:* İlk sürümde koltuk haritası, büyük tablolar ve ekleme formlarının aynı ekranda toplanması görsel karmaşıklığa yol açtı.
   * *Çözüm:* Uygulama `FluentDesignForm` + `WXI Darkness` mimarisine taşındı; her işlev kendi ferah sayfasına ayrıldı, eser ekleme/düzenleme ve internetten film çekme işlemleri modal `XtraForm` pencerelerine (`EtkinlikDuzenleForm`, `InternetFilmCekForm`) alındı.
4. **Rapor Çıktısında Deneme Sürümü Filigranı ve Kenarlık Mirası:**
   * *Zorluk:* DevExpress `XtraReport` ücretsiz deneme sürümünde baskı önizleme tepesine kırmızı değerlendirme yazısı bastığı ve üst panelin kenarlıklarını alt etiketlere miras bıraktığı görüldü.
   * *Çözüm:* `BiletXtraReport` içinde alt kontrollerin miras kenarlıkları temizlendi; ayrıca kullanıcıya tamamen temiz, filigransız Yazdır/PDF ve `.PNG` bilet çıktısı sunabilmek için GDI+ ve `PrintDocument` tabanlı `BiletOnizlemeForm` eklendi.
5. **Yapay Zeka API Erişilebilirliği ve Gizli Anahtar Güvenliği:**
   * *Zorluk:* Sunum ortamında internet bağlantısı kesilmesi veya API kotası dolması durumunda uygulamanın hata vermemesi ve API anahtarının GitHub'a sızmaması gerekiyordu.
   * *Çözüm:* Hibrit AI mimarisi kuruldu (Gemini API başarısız olursa yerel skorlama motoruna otomatik geçiş) ve `appsettings.secret.json`, `.env`, `*.db` dosyaları `.gitignore` ile korundu.

---

## 8. SONUÇ, AKADEMİK DÜRÜSTLÜK BEYANI VE KAYNAKLAR

### 8.1. Sonuç
Bu dönem projesi kapsamında Nesne Tabanlı Programlama ilkelerinin tamamını barındıran, SQLite + Entity Framework Core veritabanına bağlı, DevExpress 26.2 modern arayüz bileşenleriyle donatılmış, Strategy tasarım desenli kampanya sistemine, canlı internet film kataloğuna ve hibrit yapay zeka asistanına sahip çalışan bir **Sinema ve Tiyatro Satış Bileti Otomasyonu** başarıyla geliştirilmiştir.

### 8.2. Yapay Zeka Araçları Kullanım Beyanı (Yönerge Madde 8)
Projenin geliştirme sürecinde mimari tasarım, kod inceleme, DevExpress bileşen entegrasyonu ve hata giderme aşamalarında yapay zeka kodlama asistanından destek alınmıştır. Ayrıca uygulamanın kendi içinde izleyiciye eser önerisi ve gişe doluluk analizi sunan hibrit yapay zeka modülü (`YapayZekaAsistanServisi`) geliştirilmiştir.

### 8.3. GitHub Repo Bağlantısı
🔗 **https://github.com/duyareminezehra/sinema-tiyatro-bilet-otomasyonu**

### 8.4. Kaynaklar
* Microsoft .NET & C# Resmi Belgeleri: https://learn.microsoft.com/dotnet/csharp/
* Entity Framework Core Resmi Belgeleri: https://learn.microsoft.com/ef/core/
* DevExpress WinForms Documentation (v26.2): https://docs.devexpress.com/WindowsForms/
* Google Gemini API Documentation: https://ai.google.dev/
* Apple iTunes Search API Documentation: https://developer.apple.com/library/archive/documentation/AudioVideo/Conceptual/iTuneSearchAPI/
