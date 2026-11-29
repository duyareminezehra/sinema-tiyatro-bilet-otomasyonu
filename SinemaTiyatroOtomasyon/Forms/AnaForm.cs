using System.Drawing;
using SinemaTiyatroOtomasyon.AI;
using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;
using SinemaTiyatroOtomasyon.Services;

namespace SinemaTiyatroOtomasyon.Forms;

/// <summary>
/// Sinema ve Tiyatro Satış Bileti Otomasyonu Ana Ekranı.
/// İnteraktif Salon Koltuk Haritası, Etkinlik/Salon/Seans/Müşteri CRUD işlemleri,
/// Çok Biçimli (Polymorphic) Fiyat Hesaplama ve Yapay Zeka Kültür-Sanat Asistanını barındırır.
/// Not: DevExpress 30 günlük deneme sürümü kurulduğunda Form -> XtraForm ve DataGridView -> GridControl
/// dönüşümüne doğrudan uyumlu modüler yapıda tasarlanmıştır.
/// </summary>
public class AnaForm : Form
{
    private readonly BiletSatisServisi _servis = new();
    private readonly IYapayZekaAsistani _aiAsistan = new YapayZekaAsistanServisi();
    private readonly VizyonKatalogApiServisi _vizyonApi = new();

    // İnternetten Canlı Film Çekme (Web API) kontrolleri
    private readonly TextBox _txtInternetFilmAra = new() { PlaceholderText = "Film adı yazın (Örn: Gladiator, Interstellar, Atatürk, Joker)..." };
    private readonly ComboBox _cmbInternetSonuclari = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    // Üst KPI etiketleri
    private readonly Label _lblToplamEtkinlik = new();
    private readonly Label _lblAktifSeans = new();
    private readonly Label _lblSatilanBilet = new();
    private readonly Label _lblToplamCiro = new();

    // Sekme 1: Bilet Satış & Koltuk Seçimi kontrolleri
    private readonly ComboBox _cmbSatisSeans = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbSatisMusteri = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbBiletTipi = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _lblSeciliKoltuk = new() { Text = "Seçili Koltuk: Yok", Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), ForeColor = Color.FromArgb(180, 83, 9) };
    private readonly Label _lblHesaplananFiyat = new() { Text = "Tutar: 0,00 ₺", Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(22, 101, 52) };
    private readonly TableLayoutPanel _pnlKoltukHaritasi = new() { AutoScroll = true, BackColor = Color.FromArgb(248, 250, 252) };
    private readonly DataGridView _gridBiletler = OlusturStandartGrid();
    private string _secilenKoltukKodu = string.Empty;

    // Sekme 2: Etkinlik (Sinema & Tiyatro) CRUD kontrolleri
    private readonly ComboBox _cmbEtkinlikTuruSecim = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _txtEtkinlikBaslik = new();
    private readonly TextBox _txtEtkinlikKategori = new() { Text = "Bilim Kurgu / Dram" };
    private readonly NumericUpDown _numSure = new() { Minimum = 15, Maximum = 400, Value = 120 };
    private readonly NumericUpDown _numTabanFiyat = new() { Minimum = 20, Maximum = 5000, Value = 180, DecimalPlaces = 2 };
    private readonly NumericUpDown _numYasSiniri = new() { Minimum = 0, Maximum = 21, Value = 13 };
    private readonly NumericUpDown _numPuan = new() { Minimum = 1, Maximum = 10, Value = 8, DecimalPlaces = 1, Increment = 0.1M };
    private readonly TextBox _txtYonetmenVeyaYazar = new();
    private readonly TextBox _txtToplulukAdi = new() { Text = "Şehir Tiyatroları" };
    private readonly CheckBox _chkOzellik1 = new() { Text = "3D Format / Müzikal Eser" };
    private readonly CheckBox _chkOzellik2 = new() { Text = "Altyazılı Gösterim" };
    private readonly TextBox _txtAciklama = new() { Multiline = true, Height = 55 };
    private readonly DataGridView _gridEtkinlikler = OlusturStandartGrid();
    private int? _seciliEtkinlikId = null;

    // Sekme 3: Salon, Seans ve Müşteri CRUD kontrolleri
    private readonly TextBox _txtSalonAdi = new();
    private readonly ComboBox _cmbSalonTipi = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _numSiraSayisi = new() { Minimum = 2, Maximum = 12, Value = 5 };
    private readonly NumericUpDown _numSiraBasiKoltuk = new() { Minimum = 2, Maximum = 15, Value = 8 };
    private readonly DataGridView _gridSalonlar = OlusturStandartGrid();

    private readonly ComboBox _cmbSeansEtkinlik = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _cmbSeansSalon = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DateTimePicker _dtpSeansTarihi = new() { Format = DateTimePickerFormat.Short };
    private readonly TextBox _txtSeansSaati = new() { Text = "20:00" };
    private readonly DataGridView _gridSeanslar = OlusturStandartGrid();

    private readonly TextBox _txtMusteriAdSoyad = new();
    private readonly TextBox _txtMusteriTelefon = new();
    private readonly TextBox _txtMusteriEPosta = new();
    private readonly CheckBox _chkMusteriOgrenci = new() { Text = "Öğrenci İndirimi Hakkı Var" };
    private readonly DataGridView _gridMusteriler = OlusturStandartGrid();

    // Sekme 4: Yapay Zeka Asistanı kontrolleri
    private readonly TextBox _txtAiSoru = new()
    {
        PlaceholderText = "Örn: Hafta sonu öğrenci bütçesine uygun eğlenceli bir müzikal veya yüksek puanlı bilim kurgu filmi öner..."
    };
    private readonly RichTextBox _rtbAiYanit = new()
    {
        ReadOnly = true,
        BackColor = Color.FromArgb(15, 23, 42),
        ForeColor = Color.FromArgb(226, 232, 240),
        Font = new Font("Consolas", 10.2F)
    };

    public AnaForm()
    {
        Text = "Sinema ve Tiyatro Satış Bileti Otomasyonu | OOP Dönem Projesi";
        Size = new Size(1340, 840);
        MinimumSize = new Size(1150, 740);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);
        BackColor = Color.FromArgb(241, 245, 249);

        ArayuzuOlustur();
        TumVerileriYenile();
    }

    private void ArayuzuOlustur()
    {
        var anaYerlesim = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(10)
        };
        anaYerlesim.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
        anaYerlesim.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // 1. Üst Başlık ve İstatistik Kartları (KPI Panel)
        anaYerlesim.Controls.Add(UstIstatistikPaneliniOlustur(), 0, 0);

        // 2. Ana Sekmeler
        var tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 10F),
            ItemSize = new Size(220, 34)
        };

        var tabBiletSatis = new TabPage("🎟️ Bilet Satışı & Koltuk Seçimi") { BackColor = Color.White, Padding = new Padding(10) };
        var tabEtkinlikler = new TabPage("🎬 Sinema & 🎭 Tiyatro Yönetimi") { BackColor = Color.White, Padding = new Padding(10) };
        var tabSalonSeansMusteri = new TabPage("🏛️ Salon, Seans & Müşteri (CRUD)") { BackColor = Color.White, Padding = new Padding(10) };
        var tabYapayZeka = new TabPage("🤖 Yapay Zeka Kültür-Sanat Asistanı") { BackColor = Color.White, Padding = new Padding(10) };

        tabBiletSatis.Controls.Add(BiletSatisSekmesiniOlustur());
        tabEtkinlikler.Controls.Add(EtkinlikYonetimSekmesiniOlustur());
        tabSalonSeansMusteri.Controls.Add(SalonSeansMusteriSekmesiniOlustur());
        tabYapayZeka.Controls.Add(YapayZekaSekmesiniOlustur());

        tabControl.TabPages.AddRange(new[] { tabBiletSatis, tabEtkinlikler, tabSalonSeansMusteri, tabYapayZeka });
        anaYerlesim.Controls.Add(tabControl, 0, 1);

        Controls.Add(anaYerlesim);
    }

    private Control UstIstatistikPaneliniOlustur()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8)
        };

        for (int i = 0; i < 4; i++)
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        panel.Controls.Add(KpiKartiOlustur("VİZYON & SAHNE ESERİ", _lblToplamEtkinlik, Color.FromArgb(30, 58, 138)), 0, 0);
        panel.Controls.Add(KpiKartiOlustur("AKTİF SEANS SAYISI", _lblAktifSeans, Color.FromArgb(109, 40, 217)), 1, 0);
        panel.Controls.Add(KpiKartiOlustur("SATILAN AKTİF BİLET", _lblSatilanBilet, Color.FromArgb(15, 118, 110)), 2, 0);
        panel.Controls.Add(KpiKartiOlustur("TOPLAM GİŞE CİROSU", _lblToplamCiro, Color.FromArgb(180, 83, 9)), 3, 0);

        return panel;
    }

    private static Panel KpiKartiOlustur(string baslik, Label degerLabel, Color arkaPlan)
    {
        var kart = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = arkaPlan,
            Margin = new Padding(5, 2, 5, 2),
            Padding = new Padding(14, 8, 14, 8)
        };

        var lblBaslik = new Label
        {
            Text = baslik,
            ForeColor = Color.FromArgb(226, 232, 240),
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 20
        };

        degerLabel.Text = "0";
        degerLabel.ForeColor = Color.White;
        degerLabel.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
        degerLabel.Dock = DockStyle.Fill;
        degerLabel.TextAlign = ContentAlignment.MiddleLeft;

        kart.Controls.Add(degerLabel);
        kart.Controls.Add(lblBaslik);
        return kart;
    }

    // =========================================================================
    // SEKME 1: BİLET SATIŞI VE İNTERAKTİF KOLTUK SEÇİMİ
    // =========================================================================
    private Control BiletSatisSekmesiniOlustur()
    {
        var anaBolme = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        anaBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        anaBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));

        // SOL PANEL: Seans Seçimi + Sahne/Perde Görsel Koltuk Haritası
        var solPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(4)
        };
        solPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 185));
        solPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        solPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Satış Formu Kutusu
        var grpSatis = new GroupBox
        {
            Text = "1. Seans, Müşteri ve Bilet Türü Seçimi (Çok Biçimli Fiyat Hesaplama)",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Padding = new Padding(10)
        };

        var formGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 3
        };
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        _cmbBiletTipi.Items.AddRange(new object[] { BiletTipi.Tam, BiletTipi.Ogrenci, BiletTipi.VIP });
        _cmbBiletTipi.SelectedIndex = 0;

        _cmbSatisSeans.SelectedIndexChanged += (_, _) =>
        {
            _secilenKoltukKodu = string.Empty;
            _lblSeciliKoltuk.Text = "Seçili Koltuk: Yok";
            KoltukHaritasiniCiz();
            FiyatOnizlemesiniGuncelle();
        };
        _cmbBiletTipi.SelectedIndexChanged += (_, _) => FiyatOnizlemesiniGuncelle();
        _cmbSatisMusteri.SelectedIndexChanged += (_, _) =>
        {
            if (_cmbSatisMusteri.SelectedItem is MusteriSecimElemani m)
            {
                _cmbBiletTipi.SelectedItem = m.Musteri.OgrenciMi ? BiletTipi.Ogrenci : BiletTipi.Tam;
            }
        };

        var btnBiletKes = ButonOlustur("🎟️ Bilet Kes ve Satışı Tamamla", Color.FromArgb(22, 163, 74));
        btnBiletKes.Click += BtnBiletKes_Click;

        formGrid.Controls.Add(Etiket("Seans Seçin:"), 0, 0);
        formGrid.Controls.Add(_cmbSatisSeans, 1, 0);
        formGrid.SetColumnSpan(_cmbSatisSeans, 3);
        _cmbSatisSeans.Dock = DockStyle.Fill;

        formGrid.Controls.Add(Etiket("Müşteri:"), 0, 1);
        formGrid.Controls.Add(_cmbSatisMusteri, 1, 1);
        _cmbSatisMusteri.Dock = DockStyle.Fill;

        formGrid.Controls.Add(Etiket("Bilet Türü:"), 2, 1);
        formGrid.Controls.Add(_cmbBiletTipi, 3, 1);
        _cmbBiletTipi.Dock = DockStyle.Fill;

        formGrid.Controls.Add(_lblSeciliKoltuk, 0, 2);
        formGrid.SetColumnSpan(_lblSeciliKoltuk, 2);
        formGrid.Controls.Add(_lblHesaplananFiyat, 2, 2);
        formGrid.Controls.Add(btnBiletKes, 3, 2);

        grpSatis.Controls.Add(formGrid);
        solPanel.Controls.Add(grpSatis, 0, 0);

        // PERDE / SAHNE Şeridi
        var lblPerde = new Label
        {
            Text = "🎬  [ S İ N E M A   P E R D E S İ   /   T İ Y A T R O   S A H N E S İ ]  🎭   (Yeşil: Boş | Kırmızı: Dolu | Sarı: Seçili)",
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(30, 41, 59),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };
        solPanel.Controls.Add(lblPerde, 0, 1);

        // Koltuk Haritası Alanı
        _pnlKoltukHaritasi.Dock = DockStyle.Fill;
        _pnlKoltukHaritasi.BorderStyle = BorderStyle.FixedSingle;
        solPanel.Controls.Add(_pnlKoltukHaritasi, 0, 2);

        // SAĞ PANEL: Satılan Biletler Listesi, İptal ve CSV Rapor
        var sagPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(4)
        };
        sagPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sagPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        var grpBiletler = new GroupBox
        {
            Text = "Satılan Biletler ve Gişe Hareketleri",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F)
        };
        grpBiletler.Controls.Add(_gridBiletler);
        sagPanel.Controls.Add(grpBiletler, 0, 0);

        var altButonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(2)
        };

        var btnBiletIptal = ButonOlustur("❌ Seçili Bileti İptal Et", Color.FromArgb(220, 38, 38));
        btnBiletIptal.Width = 185;
        btnBiletIptal.Click += BtnBiletIptal_Click;

        var btnCsvRapor = ButonOlustur("📄 Satış Raporunu Dışa Aktar (.CSV)", Color.FromArgb(37, 99, 235));
        btnCsvRapor.Width = 240;
        btnCsvRapor.Click += BtnCsvRapor_Click;

        altButonBar.Controls.Add(btnBiletIptal);
        altButonBar.Controls.Add(btnCsvRapor);
        sagPanel.Controls.Add(altButonBar, 0, 1);

        anaBolme.Controls.Add(solPanel, 0, 0);
        anaBolme.Controls.Add(sagPanel, 1, 0);
        return anaBolme;
    }

    // =========================================================================
    // SEKME 2: SİNEMA VE TİYATRO ETKİNLİK YÖNETİMİ (CRUD)
    // =========================================================================
    private Control EtkinlikYonetimSekmesiniOlustur()
    {
        var bolme = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        bolme.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 430));
        bolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var grpForm = new GroupBox
        {
            Text = "Etkinlik Ekle / Güncelle (Kalıtım: SinemaFilmi & TiyatroOyunu)",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Padding = new Padding(12)
        };

        var flp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 13
        };
        flp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        flp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _cmbEtkinlikTuruSecim.Items.AddRange(new object[] { "Sinema Filmi", "Tiyatro Oyunu" });
        _cmbEtkinlikTuruSecim.SelectedIndex = 0;
        _cmbEtkinlikTuruSecim.SelectedIndexChanged += (_, _) =>
        {
            bool sinemaMi = _cmbEtkinlikTuruSecim.SelectedIndex == 0;
            _chkOzellik1.Text = sinemaMi ? "3D Projeksiyon (+40 ₺)" : "Müzikal Oyun (+60 ₺)";
            _chkOzellik2.Text = sinemaMi ? "Altyazılı Gösterim" : "2 Perdeli Klasik";
            _txtToplulukAdi.Enabled = !sinemaMi;
        };

        SatirEkle(flp, 0, "Etkinlik Tipi:", _cmbEtkinlikTuruSecim);
        SatirEkle(flp, 1, "Eser Başlığı:", _txtEtkinlikBaslik);
        SatirEkle(flp, 2, "Tür (Dram/Komedi):", _txtEtkinlikKategori);
        SatirEkle(flp, 3, "Süre (Dakika):", _numSure);
        SatirEkle(flp, 4, "Taban Fiyat (₺):", _numTabanFiyat);
        SatirEkle(flp, 5, "Yaş Sınırı:", _numYasSiniri);
        SatirEkle(flp, 6, "İzleyici Puanı (1-10):", _numPuan);
        SatirEkle(flp, 7, "Yönetmen / Yazar:", _txtYonetmenVeyaYazar);
        SatirEkle(flp, 8, "Tiyatro Topluluğu:", _txtToplulukAdi);
        SatirEkle(flp, 9, "Özel Format:", _chkOzellik1);
        SatirEkle(flp, 10, "Dil / Sahne:", _chkOzellik2);
        SatirEkle(flp, 11, "Konu Özeti:", _txtAciklama);

        var pnlButonlar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var btnEkle = ButonOlustur("➕ Yeni Kaydet", Color.FromArgb(22, 163, 74));
        btnEkle.Width = 120;
        btnEkle.Click += BtnEtkinlikEkle_Click;

        var btnGuncelle = ButonOlustur("✏️ Güncelle", Color.FromArgb(37, 99, 235));
        btnGuncelle.Width = 115;
        btnGuncelle.Click += BtnEtkinlikGuncelle_Click;

        var btnSil = ButonOlustur("🗑️ Sil", Color.FromArgb(220, 38, 38));
        btnSil.Width = 100;
        btnSil.Click += BtnEtkinlikSil_Click;

        pnlButonlar.Controls.AddRange(new Control[] { btnEkle, btnGuncelle, btnSil });
        flp.Controls.Add(pnlButonlar, 0, 12);
        flp.SetColumnSpan(pnlButonlar, 2);

        grpForm.Controls.Add(flp);

        var sagBolum = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        sagBolum.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        sagBolum.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // İNTERNETTEN CANLI FİLM ÇEKME (WEB API) KUTUSU
        var grpInternetApi = new GroupBox
        {
            Text = "🌐 Merkezi Katalogdan / İnternetten Canlı Film Çek (iTunes Türkiye Sinema Web API)",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Padding = new Padding(8)
        };

        var tblApi = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 3
        };
        tblApi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        tblApi.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 195));
        tblApi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        tblApi.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tblApi.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var btnInternetAra = ButonOlustur("🔎 İnternetten Ara", Color.FromArgb(109, 40, 217));
        btnInternetAra.Click += BtnInternetAra_Click;

        var btnVizyonPaketiCek = ButonOlustur("🌐 Güncel Popüler Vizyon Filmlerini Tek Tıkla Çek (+Seans Aç)", Color.FromArgb(15, 118, 110));
        btnVizyonPaketiCek.Click += BtnVizyonPaketiCek_Click;

        _cmbInternetSonuclari.SelectedIndexChanged += CmbInternetSonuclari_SelectedIndexChanged;

        var btnSecileniKaydet = ButonOlustur("📥 Seçili Filmi Veritabanına & Seansa Ekle", Color.FromArgb(37, 99, 235));
        btnSecileniKaydet.Click += BtnSecileniDirektKaydet_Click;

        _txtInternetFilmAra.Dock = DockStyle.Fill;
        _cmbInternetSonuclari.Dock = DockStyle.Fill;

        tblApi.Controls.Add(_txtInternetFilmAra, 0, 0);
        tblApi.Controls.Add(btnInternetAra, 1, 0);
        tblApi.Controls.Add(btnVizyonPaketiCek, 2, 0);

        tblApi.Controls.Add(_cmbInternetSonuclari, 0, 1);
        tblApi.SetColumnSpan(_cmbInternetSonuclari, 2);
        tblApi.Controls.Add(btnSecileniKaydet, 2, 1);

        grpInternetApi.Controls.Add(tblApi);

        var grpListe = new GroupBox
        {
            Text = "Kayıtlı Sinema Filmleri ve Tiyatro Oyunları (Düzenlemek İçin Satıra Tıklayın)",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.5F)
        };
        _gridEtkinlikler.SelectionChanged += GridEtkinlikler_SelectionChanged;
        grpListe.Controls.Add(_gridEtkinlikler);

        sagBolum.Controls.Add(grpInternetApi, 0, 0);
        sagBolum.Controls.Add(grpListe, 0, 1);

        bolme.Controls.Add(grpForm, 0, 0);
        bolme.Controls.Add(sagBolum, 1, 0);
        return bolme;
    }

    // =========================================================================
    // SEKME 3: SALON, SEANS VE MÜŞTERİ YÖNETİMİ (CRUD)
    // =========================================================================
    private Control SalonSeansMusteriSekmesiniOlustur()
    {
        var ucluBolme = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1
        };
        ucluBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3F));
        ucluBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3F));
        ucluBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4F));

        // 1. SÜTUN: SALONLAR
        var grpSalon = new GroupBox { Text = "1. Salon & Sahne Yönetimi", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var tblSalon = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 6, ColumnCount = 2 };
        tblSalon.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        tblSalon.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tblSalon.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblSalon.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblSalon.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblSalon.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblSalon.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        tblSalon.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _cmbSalonTipi.Items.AddRange(new object[] { "Sinema Salonu", "IMAX Sinema Salonu", "Tiyatro Sahnesi", "Oda Tiyatrosu" });
        _cmbSalonTipi.SelectedIndex = 0;

        SatirEkle(tblSalon, 0, "Salon Adı:", _txtSalonAdi);
        SatirEkle(tblSalon, 1, "Salon Tipi:", _cmbSalonTipi);
        SatirEkle(tblSalon, 2, "Sıra Sayısı:", _numSiraSayisi);
        SatirEkle(tblSalon, 3, "Sıra Başı Koltuk:", _numSiraBasiKoltuk);

        var btnSalonEkle = ButonOlustur("➕ Salon Ekle", Color.FromArgb(22, 163, 74));
        btnSalonEkle.Click += BtnSalonEkle_Click;
        tblSalon.Controls.Add(btnSalonEkle, 0, 4);
        tblSalon.SetColumnSpan(btnSalonEkle, 2);

        tblSalon.Controls.Add(_gridSalonlar, 0, 5);
        tblSalon.SetColumnSpan(_gridSalonlar, 2);
        grpSalon.Controls.Add(tblSalon);

        // 2. SÜTUN: SEANSLAR
        var grpSeans = new GroupBox { Text = "2. Seans & Gösterim Planlama", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var tblSeans = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 6, ColumnCount = 2 };
        tblSeans.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        tblSeans.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tblSeans.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblSeans.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblSeans.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblSeans.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblSeans.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        tblSeans.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        SatirEkle(tblSeans, 0, "Etkinlik:", _cmbSeansEtkinlik);
        SatirEkle(tblSeans, 1, "Salon:", _cmbSeansSalon);
        SatirEkle(tblSeans, 2, "Tarih:", _dtpSeansTarihi);
        SatirEkle(tblSeans, 3, "Saat (SS:DD):", _txtSeansSaati);

        var pnlSeansBtn = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var btnSeansEkle = ButonOlustur("➕ Seans Aç", Color.FromArgb(37, 99, 235));
        btnSeansEkle.Width = 140;
        btnSeansEkle.Click += BtnSeansEkle_Click;

        var btnSeansSil = ButonOlustur("🗑️ Seansı Sil", Color.FromArgb(220, 38, 38));
        btnSeansSil.Width = 130;
        btnSeansSil.Click += BtnSeansSil_Click;

        pnlSeansBtn.Controls.AddRange(new Control[] { btnSeansEkle, btnSeansSil });
        tblSeans.Controls.Add(pnlSeansBtn, 0, 4);
        tblSeans.SetColumnSpan(pnlSeansBtn, 2);

        tblSeans.Controls.Add(_gridSeanslar, 0, 5);
        tblSeans.SetColumnSpan(_gridSeanslar, 2);
        grpSeans.Controls.Add(tblSeans);

        // 3. SÜTUN: MÜŞTERİLER
        var grpMusteri = new GroupBox { Text = "3. İzleyici / Müşteri Kayıtları", Dock = DockStyle.Fill, Padding = new Padding(8) };
        var tblMusteri = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 6, ColumnCount = 2 };
        tblMusteri.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        tblMusteri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tblMusteri.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblMusteri.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblMusteri.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblMusteri.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        tblMusteri.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        tblMusteri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        SatirEkle(tblMusteri, 0, "Ad Soyad:", _txtMusteriAdSoyad);
        SatirEkle(tblMusteri, 1, "Telefon:", _txtMusteriTelefon);
        SatirEkle(tblMusteri, 2, "E-Posta:", _txtMusteriEPosta);
        SatirEkle(tblMusteri, 3, "İndirim:", _chkMusteriOgrenci);

        var btnMusteriEkle = ButonOlustur("➕ Müşteri Kaydet", Color.FromArgb(15, 118, 110));
        btnMusteriEkle.Click += BtnMusteriEkle_Click;
        tblMusteri.Controls.Add(btnMusteriEkle, 0, 4);
        tblMusteri.SetColumnSpan(btnMusteriEkle, 2);

        tblMusteri.Controls.Add(_gridMusteriler, 0, 5);
        tblMusteri.SetColumnSpan(_gridMusteriler, 2);
        grpMusteri.Controls.Add(tblMusteri);

        ucluBolme.Controls.Add(grpSalon, 0, 0);
        ucluBolme.Controls.Add(grpSeans, 1, 0);
        ucluBolme.Controls.Add(grpMusteri, 2, 0);
        return ucluBolme;
    }

    // =========================================================================
    // SEKME 4: YAPAY ZEKA KÜLTÜR-SANAT ASİSTANI (+10 PUAN ZORUNLU ÖZELLİK)
    // =========================================================================
    private Control YapayZekaSekmesiniOlustur()
    {
        var pnl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(8)
        };
        pnl.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        pnl.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        pnl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var grpSoru = new GroupBox
        {
            Text = "🤖 Doğal Dil ile Sinema & Tiyatro Öneri Asistanı (Gemini API + Yerel Akıllı Öneri Motoru)",
            Dock = DockStyle.Fill,
            Padding = new Padding(10)
        };

        var soruYerlesim = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        soruYerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        soruYerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));

        _txtAiSoru.Dock = DockStyle.Fill;
        _txtAiSoru.Font = new Font("Segoe UI", 11F);

        var btnAiSor = ButonOlustur("✨ Yapay Zekaya Sor", Color.FromArgb(109, 40, 217));
        btnAiSor.Click += async (_, _) => await AiOneriCalistirAsync(_txtAiSoru.Text);

        soruYerlesim.Controls.Add(_txtAiSoru, 0, 0);
        soruYerlesim.Controls.Add(btnAiSor, 1, 0);
        grpSoru.Controls.Add(soruYerlesim);

        // Hazır Senaryo Butonları
        var flpHazir = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var btnSenaryo1 = ButonOlustur("🎭 Öğrenci bütçesine uygun müzikal / tiyatro öner", Color.FromArgb(51, 65, 85));
        btnSenaryo1.Width = 310;
        btnSenaryo1.Click += async (_, _) =>
        {
            _txtAiSoru.Text = "Öğrenci bütçesine uygun eğlenceli bir müzikal veya komedi tiyatro oyunu arıyorum";
            await AiOneriCalistirAsync(_txtAiSoru.Text);
        };

        var btnSenaryo2 = ButonOlustur("🎬 Bilim kurgu ve 3D IMAX sinema filmi öner", Color.FromArgb(51, 65, 85));
        btnSenaryo2.Width = 290;
        btnSenaryo2.Click += async (_, _) =>
        {
            _txtAiSoru.Text = "Görsel efektleri güçlü 3D bilim kurgu ve macera sinema filmi öner";
            await AiOneriCalistirAsync(_txtAiSoru.Text);
        };

        var btnSenaryo3 = ButonOlustur("👨‍👩‍👧 Hafta sonu aile ve çocuklara uygun etkinlik", Color.FromArgb(51, 65, 85));
        btnSenaryo3.Width = 300;
        btnSenaryo3.Click += async (_, _) =>
        {
            _txtAiSoru.Text = "Hafta sonu ailece çocuklarla izlenebilecek kısa ve neşeli animasyon veya oyun öner";
            await AiOneriCalistirAsync(_txtAiSoru.Text);
        };

        var btnGiseAnaliz = ButonOlustur("📊 Tüm Seansların AI Gişe Doluluk Raporu", Color.FromArgb(15, 118, 110));
        btnGiseAnaliz.Width = 285;
        btnGiseAnaliz.Click += BtnGiseAnaliz_Click;

        flpHazir.Controls.AddRange(new Control[] { btnSenaryo1, btnSenaryo2, btnSenaryo3, btnGiseAnaliz });

        _rtbAiYanit.Dock = DockStyle.Fill;

        pnl.Controls.Add(grpSoru, 0, 0);
        pnl.Controls.Add(flpHazir, 0, 1);
        pnl.Controls.Add(_rtbAiYanit, 0, 2);
        return pnl;
    }

    // =========================================================================
    // VERİ YÜKLEME, KOLTUK HARİTASI ÇİZİMİ VE OLAY İŞLEYİCİLER (EVENT HANDLERS)
    // =========================================================================
    private void TumVerileriYenile()
    {
        try
        {
            var etkinlikler = _servis.TumEtkinlikleriGetir();
            var salonlar = _servis.TumSalonlariGetir();
            var seanslar = _servis.TumSeanslariDetayliGetir();
            var musteriler = _servis.TumMusterileriGetir();
            var biletler = _servis.TumBiletleriDetayliGetir();

            // 1. Üst KPI Kartlarını Güncelle
            var aktifBiletler = biletler.Where(b => !b.IptalEdildiMi).ToList();
            _lblToplamEtkinlik.Text = $"{etkinlikler.Count} Eser";
            _lblAktifSeans.Text = $"{seanslar.Count} Seans";
            _lblSatilanBilet.Text = $"{aktifBiletler.Count} Adet";
            _lblToplamCiro.Text = $"{aktifBiletler.Sum(b => b.OdenenTutar):C2}";

            // 2. Satış Sekmesi ComboBox'larını Doldur
            int? oncekiSeansId = (_cmbSatisSeans.SelectedItem as SeansSecimElemani)?.Seans.Id;
            _cmbSatisSeans.Items.Clear();
            foreach (var s in seanslar)
                _cmbSatisSeans.Items.Add(new SeansSecimElemani(s));

            if (_cmbSatisSeans.Items.Count > 0)
            {
                int idx = 0;
                if (oncekiSeansId.HasValue)
                {
                    for (int i = 0; i < _cmbSatisSeans.Items.Count; i++)
                    {
                        if (((SeansSecimElemani)_cmbSatisSeans.Items[i]!).Seans.Id == oncekiSeansId.Value)
                        {
                            idx = i;
                            break;
                        }
                    }
                }
                _cmbSatisSeans.SelectedIndex = idx;
            }

            _cmbSatisMusteri.Items.Clear();
            foreach (var m in musteriler)
                _cmbSatisMusteri.Items.Add(new MusteriSecimElemani(m));
            if (_cmbSatisMusteri.Items.Count > 0)
                _cmbSatisMusteri.SelectedIndex = 0;

            // 3. Biletler Tablosu
            _gridBiletler.DataSource = biletler.Select(b => new
            {
                b.Id,
                Kod = b.BiletKodu,
                Etkinlik = b.Seans?.Etkinlik?.Baslik ?? "-",
                Tur = b.Seans?.Etkinlik?.EtkinlikKategoriAdi ?? "-",
                Salon = b.Seans?.Salon?.SalonAdi ?? "-",
                Seans = $"{b.Seans?.SeansTarihi:dd.MM.yyyy} {b.Seans?.SeansSaati}",
                Koltuk = b.KoltukNo,
                Musteri = b.Musteri?.AdSoyad ?? "-",
                Tip = b.BiletTipi.ToString(),
                Tutar = $"{b.OdenenTutar:C2}",
                Durum = b.IptalEdildiMi ? "İPTAL" : "AKTİF"
            }).ToList();

            // 4. Etkinlikler Tablosu
            _gridEtkinlikler.DataSource = etkinlikler.Select(e => new
            {
                e.Id,
                Kategori = e.EtkinlikKategoriAdi,
                e.Baslik,
                e.Tur,
                Sure = $"{e.SureDakika} dk",
                TabanFiyat = $"{e.TabanFiyat:C2}",
                OgrenciFiyat = $"{e.FiyatHesapla(BiletTipi.Ogrenci):C2}",
                VipFiyat = $"{e.FiyatHesapla(BiletTipi.VIP):C2}",
                Puan = e.Puan,
                Detay = e.OzetBilgiGetir()
            }).ToList();

            // 5. Salonlar, Seanslar ve Müşteriler Tabloları
            _gridSalonlar.DataSource = salonlar.Select(s => new
            {
                s.Id,
                s.SalonAdi,
                s.SalonTipi,
                Duzen = $"{s.SiraSayisi}x{s.SiraBasiKoltuk}",
                Kapasite = s.ToplamKapasite
            }).ToList();

            _gridSeanslar.DataSource = seanslar.Select(s => new
            {
                s.Id,
                Etkinlik = s.Etkinlik?.Baslik ?? "-",
                Salon = s.Salon?.SalonAdi ?? "-",
                Tarih = s.SeansTarihi.ToString("dd.MM.yyyy"),
                Saat = s.SeansSaati,
                Satilan = s.Biletler.Count(b => !b.IptalEdildiMi)
            }).ToList();

            _gridMusteriler.DataSource = musteriler.Select(m => new
            {
                m.Id,
                m.AdSoyad,
                m.Telefon,
                Tip = m.OgrenciMi ? "Öğrenci" : "Tam",
                Puan = m.SadakatPuani
            }).ToList();

            // Seans Ekleme ComboBox'larını Doldur
            _cmbSeansEtkinlik.Items.Clear();
            foreach (var e in etkinlikler)
                _cmbSeansEtkinlik.Items.Add(new EtkinlikSecimElemani(e));
            if (_cmbSeansEtkinlik.Items.Count > 0)
                _cmbSeansEtkinlik.SelectedIndex = 0;

            _cmbSeansSalon.Items.Clear();
            foreach (var s in salonlar)
                _cmbSeansSalon.Items.Add(new SalonSecimElemani(s));
            if (_cmbSeansSalon.Items.Count > 0)
                _cmbSeansSalon.SelectedIndex = 0;

            KoltukHaritasiniCiz();
            FiyatOnizlemesiniGuncelle();

            if (string.IsNullOrWhiteSpace(_rtbAiYanit.Text))
            {
                _ = AiOneriCalistirAsync("Bana vizyondaki en yüksek puanlı sinema ve tiyatro eserlerini analiz et.");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Veriler yüklenirken hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void KoltukHaritasiniCiz()
    {
        _pnlKoltukHaritasi.SuspendLayout();
        _pnlKoltukHaritasi.Controls.Clear();

        if (_cmbSatisSeans.SelectedItem is not SeansSecimElemani seciliSeansElemani)
        {
            _pnlKoltukHaritasi.ResumeLayout();
            return;
        }

        var seans = seciliSeansElemani.Seans;
        var salon = seans.Salon;
        if (salon == null)
        {
            _pnlKoltukHaritasi.ResumeLayout();
            return;
        }

        var koltukSozlugu = _servis.SeansKoltukHaritasiGetir(seans.Id);

        _pnlKoltukHaritasi.RowCount = salon.SiraSayisi;
        _pnlKoltukHaritasi.ColumnCount = salon.SiraBasiKoltuk;
        _pnlKoltukHaritasi.RowStyles.Clear();
        _pnlKoltukHaritasi.ColumnStyles.Clear();

        for (int r = 0; r < salon.SiraSayisi; r++)
            _pnlKoltukHaritasi.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / salon.SiraSayisi));

        for (int c = 0; c < salon.SiraBasiKoltuk; c++)
            _pnlKoltukHaritasi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / salon.SiraBasiKoltuk));

        for (int r = 0; r < salon.SiraSayisi; r++)
        {
            char siraHarfi = (char)('A' + r);
            for (int c = 1; c <= salon.SiraBasiKoltuk; c++)
            {
                string koltukKodu = $"{siraHarfi}{c}";
                Bilet? mevcutBilet = koltukSozlugu.GetValueOrDefault(koltukKodu);
                bool doluMu = mevcutBilet != null;
                bool seciliMi = string.Equals(_secilenKoltukKodu, koltukKodu, StringComparison.OrdinalIgnoreCase);

                var btnKoltuk = new Button
                {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(4),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Tag = koltukKodu,
                    Cursor = doluMu ? Cursors.No : Cursors.Hand
                };

                if (doluMu)
                {
                    btnKoltuk.Text = $"{koltukKodu}\nDOLU";
                    btnKoltuk.BackColor = Color.FromArgb(220, 38, 38);
                    btnKoltuk.ForeColor = Color.White;
                    btnKoltuk.Click += (_, _) =>
                    {
                        MessageBox.Show(
                            $"Koltuk: {koltukKodu}\nBilet Kodu: {mevcutBilet!.BiletKodu}\nMüşteri: {mevcutBilet.Musteri?.AdSoyad}\nTür: {mevcutBilet.BiletTipi} ({mevcutBilet.OdenenTutar:C2})",
                            "Dolu Koltuk Bilgisi",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    };
                }
                else if (seciliMi)
                {
                    btnKoltuk.Text = $"{koltukKodu}\nSEÇİLİ";
                    btnKoltuk.BackColor = Color.FromArgb(234, 179, 8);
                    btnKoltuk.ForeColor = Color.FromArgb(15, 23, 42);
                }
                else
                {
                    btnKoltuk.Text = $"{koltukKodu}\nBOŞ";
                    btnKoltuk.BackColor = Color.FromArgb(22, 163, 74);
                    btnKoltuk.ForeColor = Color.White;
                    btnKoltuk.Click += (s, _) =>
                    {
                        _secilenKoltukKodu = (string)((Button)s!).Tag!;
                        _lblSeciliKoltuk.Text = $"Seçili Koltuk: {_secilenKoltukKodu}";
                        // Ön sıralar (A sırası) tiyatroda otomatik VIP önerisi yapabilir
                        KoltukHaritasiniCiz();
                        FiyatOnizlemesiniGuncelle();
                    };
                }

                _pnlKoltukHaritasi.Controls.Add(btnKoltuk, c - 1, r);
            }
        }

        _pnlKoltukHaritasi.ResumeLayout();
    }

    private void FiyatOnizlemesiniGuncelle()
    {
        if (_cmbSatisSeans.SelectedItem is SeansSecimElemani seansElemani &&
            _cmbBiletTipi.SelectedItem is BiletTipi biletTipi &&
            seansElemani.Seans.Etkinlik != null)
        {
            decimal tutar = seansElemani.Seans.Etkinlik.FiyatHesapla(biletTipi);
            _lblHesaplananFiyat.Text = $"Tutar: {tutar:C2}";
        }
    }

    private void BtnBiletKes_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_cmbSatisSeans.SelectedItem is not SeansSecimElemani seansElemani)
                throw new InvalidOperationException("Lütfen bir seans seçin.");

            if (_cmbSatisMusteri.SelectedItem is not MusteriSecimElemani musteriElemani)
                throw new InvalidOperationException("Lütfen bir müşteri seçin.");

            if (string.IsNullOrWhiteSpace(_secilenKoltukKodu))
                throw new InvalidOperationException("Lütfen koltuk haritasından yeşil renkli boş bir koltuğa tıklayın.");

            var biletTipi = (BiletTipi)(_cmbBiletTipi.SelectedItem ?? BiletTipi.Tam);

            var kesilenBilet = _servis.BiletSat(
                seansElemani.Seans.Id,
                musteriElemani.Musteri.Id,
                _secilenKoltukKodu,
                biletTipi);

            _secilenKoltukKodu = string.Empty;
            _lblSeciliKoltuk.Text = "Seçili Koltuk: Yok";
            TumVerileriYenile();

            MessageBox.Show(
                $"Bilet başarıyla oluşturuldu!\n\n" +
                $"Bilet Kodu : {kesilenBilet.BiletKodu}\n" +
                $"Etkinlik   : {seansElemani.Seans.Etkinlik?.Baslik}\n" +
                $"Koltuk No  : {kesilenBilet.KoltukNo}\n" +
                $"Bilet Türü : {kesilenBilet.BiletTipi}\n" +
                $"Ödenen     : {kesilenBilet.OdenenTutar:C2}",
                "Bilet Satışı Tamamlandı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Bilet Satış Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnBiletIptal_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_gridBiletler.CurrentRow == null)
                throw new InvalidOperationException("Lütfen tablodan iptal edilecek bileti seçin.");

            int biletId = Convert.ToInt32(_gridBiletler.CurrentRow.Cells["Id"].Value);
            string biletKodu = Convert.ToString(_gridBiletler.CurrentRow.Cells["Kod"].Value) ?? "";

            var onay = MessageBox.Show(
                $"{biletKodu} kodlu bileti iptal etmek ve koltuğu boşa çıkarmak istediğinize emin misiniz?",
                "Bilet İptal Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (onay == DialogResult.Yes)
            {
                _servis.BiletIptalEt(biletId);
                TumVerileriYenile();
                MessageBox.Show("Bilet iptal edildi ve koltuk tekrar satışa açıldı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "İptal İşlemi Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnCsvRapor_Click(object? sender, EventArgs e)
    {
        try
        {
            using var sfd = new SaveFileDialog
            {
                Title = "Gişe Satış Raporunu Kaydet",
                Filter = "CSV Dosyası (*.csv)|*.csv",
                FileName = $"GiseSatisRaporu_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                File.WriteAllText(sfd.FileName, _servis.SatisRaporuCsvOlustur(), System.Text.Encoding.UTF8);
                MessageBox.Show($"Satış raporu başarıyla dışa aktarıldı:\n{sfd.FileName}", "Rapor Hazır", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Rapor oluşturulurken hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GridEtkinlikler_SelectionChanged(object? sender, EventArgs e)
    {
        if (_gridEtkinlikler.CurrentRow == null) return;
        int id = Convert.ToInt32(_gridEtkinlikler.CurrentRow.Cells["Id"].Value);
        var bulunan = _servis.TumEtkinlikleriGetir().FirstOrDefault(x => x.Id == id);
        if (bulunan == null) return;

        _seciliEtkinlikId = bulunan.Id;
        _txtEtkinlikBaslik.Text = bulunan.Baslik;
        _txtEtkinlikKategori.Text = bulunan.Tur;
        _numSure.Value = Math.Clamp(bulunan.SureDakika, 15, 400);
        _numTabanFiyat.Value = Math.Clamp(bulunan.TabanFiyat, 20, 5000);
        _numYasSiniri.Value = Math.Clamp(bulunan.YasSiniri, 0, 21);
        _numPuan.Value = (decimal)Math.Clamp(bulunan.Puan, 1.0, 10.0);
        _txtAciklama.Text = bulunan.Aciklama;

        if (bulunan is SinemaFilmi film)
        {
            _cmbEtkinlikTuruSecim.SelectedIndex = 0;
            _txtYonetmenVeyaYazar.Text = film.Yonetmen;
            _chkOzellik1.Checked = film.Format3DMi;
            _chkOzellik2.Checked = film.AltYaziliMi;
        }
        else if (bulunan is TiyatroOyunu oyun)
        {
            _cmbEtkinlikTuruSecim.SelectedIndex = 1;
            _txtYonetmenVeyaYazar.Text = oyun.Yazar;
            _txtToplulukAdi.Text = oyun.ToplulukAdi;
            _chkOzellik1.Checked = oyun.MuzikalMi;
            _chkOzellik2.Checked = oyun.PerdeSayisi >= 2;
        }
    }

    private Etkinlik FormdanEtkinlikNesnesiOlustur()
    {
        bool sinemaMi = _cmbEtkinlikTuruSecim.SelectedIndex == 0;
        Etkinlik etkinlik = sinemaMi
            ? new SinemaFilmi
            {
                Yonetmen = _txtYonetmenVeyaYazar.Text.Trim(),
                Format3DMi = _chkOzellik1.Checked,
                AltYaziliMi = _chkOzellik2.Checked
            }
            : new TiyatroOyunu
            {
                Yazar = _txtYonetmenVeyaYazar.Text.Trim(),
                ToplulukAdi = _txtToplulukAdi.Text.Trim(),
                MuzikalMi = _chkOzellik1.Checked,
                PerdeSayisi = _chkOzellik2.Checked ? 2 : 1
            };

        etkinlik.Baslik = _txtEtkinlikBaslik.Text;
        etkinlik.Tur = _txtEtkinlikKategori.Text.Trim();
        etkinlik.SureDakika = (int)_numSure.Value;
        etkinlik.TabanFiyat = _numTabanFiyat.Value;
        etkinlik.YasSiniri = (int)_numYasSiniri.Value;
        etkinlik.Puan = (double)_numPuan.Value;
        etkinlik.Aciklama = _txtAciklama.Text.Trim();
        return etkinlik;
    }

    private void BtnEtkinlikEkle_Click(object? sender, EventArgs e)
    {
        try
        {
            var yeni = FormdanEtkinlikNesnesiOlustur();
            _servis.EtkinlikEkle(yeni);
            TumVerileriYenile();
            MessageBox.Show($"'{yeni.Baslik}' ({yeni.EtkinlikKategoriAdi}) başarıyla eklendi.", "Kayıt Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnEtkinlikGuncelle_Click(object? sender, EventArgs e)
    {
        try
        {
            if (!_seciliEtkinlikId.HasValue)
                throw new InvalidOperationException("Lütfen tablodan güncellenecek bir etkinlik seçin.");

            var guncel = FormdanEtkinlikNesnesiOlustur();
            guncel.Id = _seciliEtkinlikId.Value;
            _servis.EtkinlikGuncelle(guncel);
            TumVerileriYenile();
            MessageBox.Show($"'{guncel.Baslik}' bilgileri güncellendi.", "Güncelleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Güncelleme Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnEtkinlikSil_Click(object? sender, EventArgs e)
    {
        try
        {
            if (!_seciliEtkinlikId.HasValue)
                throw new InvalidOperationException("Lütfen silinecek etkinliği seçin.");

            var onay = MessageBox.Show("Seçili etkinliği ve bağlı seanslarını silmek istediğinize emin misiniz?", "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (onay == DialogResult.Yes)
            {
                _servis.EtkinlikSil(_seciliEtkinlikId.Value);
                _seciliEtkinlikId = null;
                TumVerileriYenile();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void BtnInternetAra_Click(object? sender, EventArgs e)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            var bulunanFilmler = await _vizyonApi.InternettenFilmAraAsync(_txtInternetFilmAra.Text);

            _cmbInternetSonuclari.Items.Clear();
            foreach (var f in bulunanFilmler)
                _cmbInternetSonuclari.Items.Add(new InternetFilmSecimElemani(f));

            if (_cmbInternetSonuclari.Items.Count > 0)
            {
                _cmbInternetSonuclari.SelectedIndex = 0;
                MessageBox.Show(
                    $"İnternet kataloğundan {_cmbInternetSonuclari.Items.Count} film bulundu!\n" +
                    "Seçilen filmin tüm bilgileri (başlık, yönetmen, süre, tür, yaş sınırı ve özet) sol taraftaki forma otomatik dolduruldu.",
                    "Canlı Katalog Sonucu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Aranan kriterde film bulunamadı. Farklı bir film adı deneyin.", "Sonuç Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"İnternet kataloğuna bağlanırken hata oluştu:\n{ex.Message}", "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void CmbInternetSonuclari_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_cmbInternetSonuclari.SelectedItem is not InternetFilmSecimElemani secim)
            return;

        var film = secim.Film;
        _cmbEtkinlikTuruSecim.SelectedIndex = 0; // Sinema Filmi
        _txtEtkinlikBaslik.Text = film.Baslik;
        _txtEtkinlikKategori.Text = film.Tur;
        _numSure.Value = Math.Clamp(film.SureDakika, 15, 400);
        _numTabanFiyat.Value = Math.Clamp(film.TabanFiyat, 20, 5000);
        _numYasSiniri.Value = Math.Clamp(film.YasSiniri, 0, 21);
        _numPuan.Value = (decimal)Math.Clamp(film.Puan, 1.0, 10.0);
        _txtYonetmenVeyaYazar.Text = film.Yonetmen;
        _chkOzellik1.Checked = film.Format3DMi;
        _chkOzellik2.Checked = film.AltYaziliMi;
        _txtAciklama.Text = film.Aciklama;
    }

    private void BtnSecileniDirektKaydet_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_cmbInternetSonuclari.SelectedItem is not InternetFilmSecimElemani secim)
                throw new InvalidOperationException("Önce internetten bir film aratıp listeden seçin.");

            var mevcutlar = _servis.TumEtkinlikleriGetir();
            if (mevcutlar.Any(x => string.Equals(x.Baslik, secim.Film.Baslik, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"'{secim.Film.Baslik}' zaten veritabanında kayıtlı!");

            _servis.EtkinlikEkle(secim.Film);

            // Otomatik olarak ilk uygun sinema salonuna seans da aç
            var salon = _servis.TumSalonlariGetir().FirstOrDefault();
            if (salon != null)
            {
                string otomatikSaat = $"{14 + (DateTime.Now.Second % 8)}:15";
                try
                {
                    _servis.SeansEkle(secim.Film.Id, salon.Id, DateTime.Today.AddDays(1), otomatikSaat);
                }
                catch
                {
                    // Saat çakışması olursa seans eklemeyi atla
                }
            }

            TumVerileriYenile();
            MessageBox.Show(
                $"'{secim.Film.Baslik}' internetten çekilerek veritabanına kaydedildi ve otomatik seans açıldı!",
                "Katalogdan Eklendi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async void BtnVizyonPaketiCek_Click(object? sender, EventArgs e)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            var cekilenFilmler = await _vizyonApi.GuncelVizyonPaketiniCekAsync();
            var mevcutlar = _servis.TumEtkinlikleriGetir();
            var salonlar = _servis.TumSalonlariGetir();
            int eklenenSayisi = 0;
            int saatSayaci = 13;

            foreach (var film in cekilenFilmler)
            {
                if (mevcutlar.Any(x => string.Equals(x.Baslik, film.Baslik, StringComparison.OrdinalIgnoreCase)))
                    continue;

                _servis.EtkinlikEkle(film);
                eklenenSayisi++;

                if (salonlar.Count > 0)
                {
                    var hedefSalon = salonlar[eklenenSayisi % salonlar.Count];
                    try
                    {
                        _servis.SeansEkle(film.Id, hedefSalon.Id, DateTime.Today.AddDays(1), $"{saatSayaci}:45");
                        saatSayaci += 2;
                    }
                    catch
                    {
                        // Çakışma olursa devam et
                    }
                }
            }

            TumVerileriYenile();
            MessageBox.Show(
                eklenenSayisi > 0
                    ? $"İnternet sinema kataloğundan {eklenenSayisi} yeni popüler vizyon filmi çekildi, veritabanına kaydedildi ve salonlara otomatik seansları açıldı!"
                    : "Güncel vizyon paketindeki tüm filmler zaten veritabanınızda mevcut.",
                "Canlı Vizyon Senkronizasyonu",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Vizyon filmleri çekilirken hata oluştu:\n{ex.Message}", "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void BtnSalonEkle_Click(object? sender, EventArgs e)
    {
        try
        {
            var salon = new Salon
            {
                SalonAdi = _txtSalonAdi.Text,
                SalonTipi = _cmbSalonTipi.SelectedItem?.ToString() ?? "Sinema Salonu",
                SiraSayisi = (int)_numSiraSayisi.Value,
                SiraBasiKoltuk = (int)_numSiraBasiKoltuk.Value
            };
            _servis.SalonEkle(salon);
            _txtSalonAdi.Clear();
            TumVerileriYenile();
            MessageBox.Show($"'{salon.SalonAdi}' ({salon.ToplamKapasite} koltuk) eklendi.", "Salon Eklendi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Salon Ekleme Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnSeansEkle_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_cmbSeansEtkinlik.SelectedItem is not EtkinlikSecimElemani etk)
                throw new InvalidOperationException("Lütfen bir etkinlik seçin.");
            if (_cmbSeansSalon.SelectedItem is not SalonSecimElemani sal)
                throw new InvalidOperationException("Lütfen bir salon seçin.");

            _servis.SeansEkle(etk.Etkinlik.Id, sal.Salon.Id, _dtpSeansTarihi.Value, _txtSeansSaati.Text);
            TumVerileriYenile();
            MessageBox.Show("Yeni seans başarıyla planlandı.", "Seans Açıldı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Seans Planlama Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnSeansSil_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_gridSeanslar.CurrentRow == null)
                throw new InvalidOperationException("Lütfen silinecek seansı tablodan seçin.");
            int id = Convert.ToInt32(_gridSeanslar.CurrentRow.Cells["Id"].Value);
            _servis.SeansSil(id);
            TumVerileriYenile();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Seans Silme Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnMusteriEkle_Click(object? sender, EventArgs e)
    {
        try
        {
            var musteri = new Musteri
            {
                AdSoyad = _txtMusteriAdSoyad.Text,
                Telefon = _txtMusteriTelefon.Text,
                EPosta = _txtMusteriEPosta.Text,
                OgrenciMi = _chkMusteriOgrenci.Checked
            };
            _servis.MusteriEkle(musteri);
            _txtMusteriAdSoyad.Clear();
            _txtMusteriTelefon.Clear();
            _txtMusteriEPosta.Clear();
            TumVerileriYenile();
            MessageBox.Show($"Müşteri '{musteri.AdSoyad}' kaydedildi.", "Müşteri Eklendi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Müşteri Kayıt Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task AiOneriCalistirAsync(string kullaniciSorusu)
    {
        _rtbAiYanit.Text = "⏳ Yapay zeka kültür-sanat asistanı vizyondaki sinema ve tiyatro eserlerini analiz ediyor...";
        var etkinlikler = _servis.TumEtkinlikleriGetir();
        string yanit = await _aiAsistan.OneriUretAsync(kullaniciSorusu, etkinlikler);
        _rtbAiYanit.Text = yanit;
    }

    private void BtnGiseAnaliz_Click(object? sender, EventArgs e)
    {
        var seanslar = _servis.TumSeanslariDetayliGetir();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("📈 YAPAY ZEKA GİŞE DOLULUK VE SEANS PERFORMANS RAPORU");
        sb.AppendLine(new string('═', 64));

        foreach (var s in seanslar)
        {
            if (s.Etkinlik == null || s.Salon == null) continue;
            int satilan = s.Biletler.Count(b => !b.IptalEdildiMi);
            sb.AppendLine($"📅 Seans: {s.SeansTarihi:dd.MM.yyyy} {s.SeansSaati} | Salon: {s.Salon.SalonAdi}");
            sb.AppendLine(_aiAsistan.EtkinlikOzetVeAnalizOlustur(s.Etkinlik, satilan, s.Salon.ToplamKapasite));
            sb.AppendLine(new string('─', 64));
        }

        _rtbAiYanit.Text = sb.ToString();
    }

    // =========================================================================
    // YARDIMCI UI METOTLARI VE COMBOBOX SARMALAYICI SINIFLAR
    // =========================================================================
    private static DataGridView OlusturStandartGrid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false
        };
    }

    private static Label Etiket(string metin) => new()
    {
        Text = metin,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Segoe UI", 9F)
    };

    private static Button ButonOlustur(string metin, Color renk) => new()
    {
        Text = metin,
        Dock = DockStyle.Fill,
        BackColor = renk,
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI Semibold", 9F),
        Cursor = Cursors.Hand,
        Margin = new Padding(3)
    };

    private static void SatirEkle(TableLayoutPanel panel, int satir, string etiket, Control kontrol)
    {
        panel.Controls.Add(Etiket(etiket), 0, satir);
        kontrol.Dock = DockStyle.Fill;
        panel.Controls.Add(kontrol, 1, satir);
    }

    private sealed record SeansSecimElemani(Seans Seans)
    {
        public override string ToString() => Seans.SeansEtiketi;
    }

    private sealed record MusteriSecimElemani(Musteri Musteri)
    {
        public override string ToString() => $"{Musteri.AdSoyad} ({(Musteri.OgrenciMi ? "Öğrenci" : "Tam")})";
    }

    private sealed record EtkinlikSecimElemani(Etkinlik Etkinlik)
    {
        public override string ToString() => $"[{Etkinlik.EtkinlikKategoriAdi}] {Etkinlik.Baslik}";
    }

    private sealed record SalonSecimElemani(Salon Salon)
    {
        public override string ToString() => $"{Salon.SalonAdi} ({Salon.ToplamKapasite} Koltuk)";
    }

    private sealed record InternetFilmSecimElemani(SinemaFilmi Film)
    {
        public override string ToString() => $"{Film.Baslik} | Yön: {Film.Yonetmen} | {Film.Tur} ({Film.SureDakika} dk)";
    }
}
