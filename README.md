# 🎬 CINE & STAGE PRO — Sinema ve Tiyatro Satış Bileti Otomasyonu

**Nesne Tabanlı Programlama (2. Sınıf) Bireysel Dönem Projesi**

CINE & STAGE PRO; sinema salonları ve tiyatro sahnelerindeki etkinliklerin (vizyon filmleri ve sahne oyunları), salon/koltuk düzenlerinin, seansların, izleyicilerin, kampanya/indirim stratejilerinin ve bilet satış süreçlerinin **Nesne Tabanlı Programlama (OOP)** ilkelerine uygun olarak yönetilmesini sağlayan **DevExpress 26.2 + .NET 10 Windows Forms** masaüstü otomasyon uygulamasıdır.

---

## 🚀 Öne Çıkan Özellikler

1. **Modern DevExpress 26.2 `FluentDesignForm` Arayüzü & Canlı Tema Değiştirici:**
   - Hamburger **`AccordionControl`** yan menü, akıcı **`NavigationFrame`** sayfa geçişleri ve **WXI Darkness** yuvarlatılmış koyu sinema teması (sağ üstten *Office 2019 Black, The Bezier Fireball, WXI Clearness, WXI Calmness* temalarına canlı geçiş).
2. **Genel Bakış Dashboard & Canlı Grafikler (`ChartControl` + `ProgressBarControl`):**
   - Eser bazlı gişe hasılatı **Sütun Grafiği (`Bar`)**, Tam/Öğrenci/VIP bilet dağılımı **Halka Grafiği (`Doughnut`)** ve seans bazlı canlı doluluk çubukları.
3. **İnteraktif Salon & Sahne Koltuk Haritası + Canlı Barkodlu Bilet Fişi:**
   - Kavisli parlak sinema perdesi / sahne çizimi, orta yürüyüş koridorlu dinamik koltuk matrisi (`👑 VIP`, `💺 Boş`, `⭐ Seçili`, `Dolu`) ve sağda anlık güncellenen afişli/barkodlu VIP bilet önizleme kartı.
4. **Çok Biçimli Fiyatlandırma & Strategy Tasarım Deseni (`IIndirimStratejisi`):**
   - `SinemaFilmi` (3D farkı +40 ₺, Öğrenci %25, VIP %40) ve `TiyatroOyunu` (Müzikal farkı +60 ₺, Öğrenci %35, VIP %50) kendi fiyatını `override` ederek hesaplar.
   - **6 Farklı Kampanya Stratejisi:** *Otomatik En Avantajlı Kampanya, Çarşamba Halk Günü (%25), Gündüz Matine (%20), Sadakat Üyesi (%15), Tiyatro Sever Özel (%15), VIP Kulüp (%10)*.
5. **Canlı Film Afiş Vitrini & İnternet Sinema Web API Entegrasyonu:**
   - Apple iTunes Türkiye Sinema Katalog API'sinden (`HttpClient`) gerçek film bilgilerini (yönetmen, dakika süresi, tür, yaş sınırı, konu özeti) ve **orijinal yüksek çözünürlüklü posterlerini** canlı indirir, önbellekler ve otomatik seans açar.
6. **🤖 Hibrit Yapay Zeka Kültür-Sanat Asistanı:**
   - Ortam değişkeninde (`GEMINI_API_KEY`) veya `.gitignore` ile korunan `appsettings.secret.json` dosyasında anahtar varsa **Google Gemini API** ile canlı yanıt üretir; internet/anahtar yoksa **Yerel Çok Kriterli Skorlama & Doğal Dil Motoru** ile kesintisiz eser önerisi ve gişe doluluk analizi sunar.
7. **Raporlama ve Dışa Aktarma:**
   - DevExpress **`GridControl`** üzerinden arama, gruplama, alt toplam (Summary Footer) ve tek tıkla **Excel (`.xlsx`)** / **PDF (`.pdf`)** dışa aktarma.
   - Yüksek çözünürlüklü **VIP Bilet Önizleme (`BiletOnizlemeForm`)** ile filigransız **Yazdır / PDF** ve **`.PNG`** bilet çıktısı (+ DevExpress `XtraReport` QR rapor sınıfı).

---

## 🧱 Nesne Tabanlı Programlama (OOP) Mimarisi

Proje **Arayüz (`Forms`, `Reports`) — İş Mantığı (`Services`, `Strategies`, `AI`) — Veri Erişimi (`Data`) — Varlıklar (`Models`, `Interfaces`)** şeklinde katmanlı olarak tasarlanmıştır:

| OOP Kavramı | Uygulandığı Sınıf / Dosya | Açıklama |
| :--- | :--- | :--- |
| **Soyut Sınıf (`abstract class`)** | `BaseEntity`, `Etkinlik` | Ortak özellikler (`Id`, `Baslik`, `TabanFiyat`) ve soyut `FiyatHesapla()` sözleşmesi tanımlanmıştır. |
| **Kalıtım (`Inheritance`)** | `SinemaFilmi : Etkinlik`, `TiyatroOyunu : Etkinlik` | Sinema ve tiyatro eserleri `Etkinlik` soyut sınıfından türetilmiştir (EF Core TPH kalıtımı). |
| **Çok Biçimlilik (`Polymorphism`)** | `FiyatHesapla(BiletTipi)`, `OzetBilgiGetir()` | Alt sınıflar bilet fiyatını kendi kurallarına (3D, Müzikal, Öğrenci, VIP) göre `override` eder. |
| **Strategy Tasarım Deseni** | `IIndirimStratejisi`, `IndirimYoneticisi`, `Strategies/` | Kampanya ve indirim kuralları Açık/Kapalı (Open-Closed) ilkesine uygun ayrı strateji sınıflarına ayrılmıştır. |
| **Kapsülleme (`Encapsulation`)** | `Etkinlik`, `Salon`, `Musteri`, `Bilet` | Özel alanlar (`_baslik`, `_tabanFiyat`, `_siraSayisi` vb.) property setter'larında doğrulanır. |
| **Arayüzler (`interface`)** | `IFiyatHesaplanabilir`, `IRepository<T>`, `IYapayZekaAsistani`, `IVizyonKatalogServisi`, `IIndirimStratejisi` | Katmanlar arası gevşek bağlılık (loose coupling) arayüzlerle sağlanmıştır. |
| **Generic Yapılar & Koleksiyonlar** | `GenericRepository<T>`, `List<T>`, `Dictionary<string, Bilet?>` | Veritabanı CRUD işlemleri generic repository ile, salon koltuk doluluğu `Dictionary` ile yönetilir. |
| **İstisna Yönetimi (`try/catch`)** | `AnaForm`, `BiletSatisServisi`, `YapayZekaAsistanServisi` | Çifte koltuk satışı, seans çakışması, ağ/API hataları ve doğrulama istisnaları kullanıcıya anlamlı mesajlarla sunulur. |

---

## 🗄️ Veritabanı Tasarımı (SQLite & Entity Framework Core)

Uygulama kurulum gerektirmeyen **SQLite** veritabanı ve **Entity Framework Core** kullanır:
- **`Etkinlikler`** (`SinemaFilmi` ve `TiyatroOyunu` — `EtkinlikTipi` discriminator sütunu ile TPH Kalıtım Tablosu)
- **`Salonlar`** (`1 → N` Seanslar)
- **`Seanslar`** (`EtkinlikId`, `SalonId` yabancı anahtarları)
- **`Musteriler`** (`1 → N` Biletler)
- **`Biletler`** (`SeansId`, `MusteriId`, `UygulananKampanya`, `IndirimTutari`, `OdenenTutar`)

> İlk çalıştırmada `VeritabaniBaslatici.VeritabaniniHazirla()` metodu tabloları, güvenli şema güncellemelerini ve örnek sinema/tiyatro verilerini otomatik oluşturur.

---

## 🛠️ Kurulum ve Çalıştırma Adımları

### Gereksinimler
- **Visual Studio 2026** (veya .NET 10 SDK destekli Visual Studio)
- **.NET 10.0 SDK (`net10.0-windows`)**
- **DevExpress 26.2** (`WinForms Controls` & `Reporting for WinForms` — 30 günlük ücretsiz deneme)

### Çalıştırma
1. Repoyu klonlayın:
   ```bash
   git clone https://github.com/duyareminezehra/sinema-tiyatro-bilet-otomasyonu.git
   cd sinema-tiyatro-bilet-otomasyonu
   ```
2. `SinemaTiyatroOtomasyon.sln` dosyasını Visual Studio ile açın ve **Başlat (F5)** tuşuna basın — veya terminalden çalıştırın:
   ```powershell
   dotnet restore
   dotnet run --project SinemaTiyatroOtomasyon
   ```
3. *(İsteğe Bağlı — Bulut AI)* Google Gemini API kullanmak için `GEMINI_API_KEY` ortam değişkeni tanımlayabilir veya çalışma dizinine `{"GeminiApiKey": "..."}` içerikli `appsettings.secret.json` dosyası ekleyebilirsiniz. *(Bu dosya `.gitignore` ile korunur ve repoya yüklenmez. Anahtar girilmezse Yerel Akıllı Öneri Motoru otomatik çalışır.)*
