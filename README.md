# 🎬 Sinema ve Tiyatro Satış Bileti Otomasyonu

**Nesne Tabanlı Programlama (2. Sınıf) Dönem Projesi**

Bu proje, sinema salonları ve tiyatro sahnelerindeki etkinliklerin (vizyon filmleri ve sahne oyunları), salon/koltuk düzenlerinin, seansların, izleyicilerin ve bilet satış süreçlerinin nesne tabanlı programlama (OOP) ilkelerine uygun olarak yönetilmesini sağlayan masaüstü (Windows Forms) otomasyon uygulamasıdır.

---

## 🚀 Öne Çıkan Özellikler

1. **İnteraktif Salon & Sahne Koltuk Haritası:** Seçilen seansın salon boyutuna göre (`Sıra x Koltuk`) dinamik koltuk matrisi üretilir. Boş (yeşil), dolu (kırmızı) ve seçili (sarı) koltuklar görsel olarak yönetilir.
2. **Çok Biçimli (Polymorphic) Bilet Fiyatlandırma:**
   - **Sinema Filmleri (`SinemaFilmi`):** 3D projeksiyon farkı (+40 ₺), Öğrenci (%25 indirim) ve VIP (%40 fark) kurallarına göre kendi fiyatını hesaplar.
   - **Tiyatro Oyunları (`TiyatroOyunu`):** Canlı orkestralı müzikal farkı (+60 ₺), Öğrenci (%35 indirim) ve VIP Protokol (%50 fark) kurallarına göre kendi fiyatını hesaplar.
3. **Tam Kapsamlı CRUD İşlemleri:** Etkinlik, Salon, Seans (saat çakışma kontrolü ile), Müşteri ve Bilet (satış/iptal) işlemleri ilişkili SQLite veritabanı üzerinde gerçekleştirilir.
4. **🤖 Hibrit Yapay Zeka Kültür-Sanat Asistanı:**
   - **Bulut LLM (Google Gemini API):** Ortam değişkeninde (`GEMINI_API_KEY`) veya `.gitignore` ile korunan `appsettings.secret.json` dosyasında anahtar tanımlıysa `HttpClient` ile canlı doğal dil önerisi üretir.
   - **Yerel Akıllı Öneri & Gişe Analiz Motoru:** İnternet veya API anahtarı olmadığında doğal dil anahtar kelime/tür/bütçe skorlama algoritması ile izleyiciye en uygun eserleri önerir ve seans doluluk tahminleri üretir.
5. **Dışa Aktarma (.CSV Raporlama):** Tüm gişe satış hareketlerini Excel uyumlu `.csv` formatında dışa aktarır.

---

## 🧱 Nesne Tabanlı Programlama (OOP) Mimarisi

Proje **Arayüz (`Forms`) — İş Mantığı (`Services` & `AI`) — Veri Erişimi (`Data`) — Varlıklar (`Models` & `Interfaces`)** şeklinde katmanlı olarak tasarlanmıştır:

| OOP Kavramı | Uygulandığı Sınıf / Dosya | Açıklama |
| :--- | :--- | :--- |
| **Soyut Sınıf (`abstract class`)** | `BaseEntity`, `Etkinlik` | Ortak özellikler (`Id`, `OlusturulmaTarihi`, `Baslik`, `TabanFiyat`) ve soyut `FiyatHesapla()` metodu tanımlanmıştır. |
| **Kalıtım (`Inheritance`)** | `SinemaFilmi : Etkinlik`, `TiyatroOyunu : Etkinlik` | Sinema ve tiyatro eserleri `Etkinlik` sınıfından türetilmiştir. |
| **Çok Biçimlilik (`Polymorphism`)** | `FiyatHesapla(BiletTipi)`, `OzetBilgiGetir()` | Alt sınıflar bilet fiyatını kendi kurallarına (3D, Müzikal, Öğrenci, VIP) göre `override` ederek hesaplar. |
| **Kapsülleme (`Encapsulation`)** | `Etkinlik`, `Salon`, `Musteri`, `Bilet` | Özel alanlar (`_baslik`, `_tabanFiyat`, `_siraSayisi`) property setter'larında doğrulanır; geçersiz veride `ArgumentException` fırlatılır. |
| **Arayüzler (`interface`)** | `IFiyatHesaplanabilir`, `IRepository<T>`, `IYapayZekaAsistani` | Katmanlar arası sözleşmeler ve soyutlamalar arayüzlerle sağlanmıştır. |
| **Generic Yapılar & Koleksiyonlar** | `GenericRepository<T>`, `List<T>`, `Dictionary<string, Bilet?>` | Koltuk doluluk haritası `Dictionary<string, Bilet?>` ile, veritabanı işlemleri `GenericRepository<T>` ile yönetilir. |
| **İstisna Yönetimi (`try/catch`)** | `AnaForm`, `BiletSatisServisi`, `YapayZekaAsistanServisi` | Çifte koltuk satışı, seans çakışması ve veri doğrulama hataları yakalanarak kullanıcıya anlamlı mesajlarla gösterilir. |

---

## 🗄️ Veritabanı Tasarımı (SQLite & Entity Framework Core)

Uygulama kurulum gerektirmeyen **SQLite** veritabanını ve **Entity Framework Core** ORM aracını kullanır:
- **`Etkinlikler`** (`SinemaFilmi` ve `TiyatroOyunu` — TPH Kalıtım Tablosu)
- **`Salonlar`** (`1 -> N` Seanslar ile ilişkili)
- **`Seanslar`** (`EtkinlikId` ve `SalonId` yabancı anahtarları ile ilişkili)
- **`Musteriler`** (`1 -> N` Biletler ile ilişkili)
- **`Biletler`** (`SeansId` ve `MusteriId` yabancı anahtarları ile ilişkili)

> Uygulama ilk çalıştırıldığında `VeritabaniBaslatici.VeritabaniniHazirla()` metodu veritabanını ve örnek sinema/tiyatro verilerini otomatik olarak oluşturur.

---

## 🛠️ Kurulum ve Çalıştırma Adımları

1. Repoyu bilgisayarınıza klonlayın:
   ```bash
   git clone <REPO_URL>
   cd "Sinema ve tiyatro satış bileti otomasyon"
   ```
2. `SinemaTiyatroOtomasyon.sln` dosyasını **Visual Studio 2026** (veya Visual Studio 2022) ile açın.
3. NuGet paketlerini geri yükleyin ve çalıştırın:
   ```bash
   dotnet restore
   dotnet run --project SinemaTiyatroOtomasyon/SinemaTiyatroOtomasyon.csproj
   ```
4. *(İsteğe Bağlı - Bulut AI)* Google Gemini API kullanmak isterseniz `GEMINI_API_KEY` ortam değişkenini tanımlayabilir veya çalışma dizinine `{"GeminiApiKey": "AIza..."}` içerikli `appsettings.secret.json` dosyası ekleyebilirsiniz. Tanımlanmazsa **Yerel Akıllı Öneri Motoru** otomatik çalışır.
