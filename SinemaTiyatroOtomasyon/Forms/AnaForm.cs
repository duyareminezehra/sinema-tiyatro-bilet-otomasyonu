using System.Drawing;
using System.Drawing.Drawing2D;
using SinemaTiyatroOtomasyon.AI;
using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;
using SinemaTiyatroOtomasyon.Services;
using SinemaTiyatroOtomasyon.Strategies;

namespace SinemaTiyatroOtomasyon.Forms;

/// <summary>
/// Sinema ve Tiyatro Satış Bileti Otomasyonu — Sinematik Koyu & Altın Lüks Arayüz.
/// Modern Sol Yan Menü (Sidebar), Canlı Film/Tiyatro Afiş Vitrini, Kavisli Parlak Sahne/Perde,
/// Barkodlu Görsel Bilet Fişi Önizlemesi ve Hibrit Yapay Zeka Asistanını barındırır.
/// </summary>
public class AnaForm : Form
{
    // --- SİNEMATİK RENK PALETİ (Obsidian & Cinema Gold) ---
    private static readonly Color RenkArkaPlan = Color.FromArgb(11, 15, 25);       // #0B0F19
    private static readonly Color RenkSidebar = Color.FromArgb(15, 21, 35);        // #0F1523
    private static readonly Color RenkKart = Color.FromArgb(22, 30, 46);           // #161E2E
    private static readonly Color RenkKartAcik = Color.FromArgb(30, 41, 59);       // #1E293B
    private static readonly Color RenkGirdi = Color.FromArgb(15, 23, 42);          // #0F172A
    private static readonly Color RenkAltin = Color.FromArgb(245, 158, 11);        // #F59E0B
    private static readonly Color RenkAltinAcik = Color.FromArgb(251, 191, 36);    // #FBBF24
    private static readonly Color RenkKadifeKirmizi = Color.FromArgb(225, 29, 72); // #E11D48
    private static readonly Color RenkZumrutYesil = Color.FromArgb(16, 185, 129);  // #10B981
    private static readonly Color RenkSafirMavi = Color.FromArgb(37, 99, 235);     // #2563EB
    private static readonly Color RenkMor = Color.FromArgb(124, 58, 237);          // #7C3AED
    private static readonly Color RenkMetinBeyaz = Color.FromArgb(248, 250, 252);
    private static readonly Color RenkMetinGri = Color.FromArgb(148, 163, 184);

    private readonly BiletSatisServisi _servis = new();
    private readonly IYapayZekaAsistani _aiAsistan = new YapayZekaAsistanServisi();
    private readonly VizyonKatalogApiServisi _vizyonApi = new();
    private readonly IndirimYoneticisi _indirimYoneticisi = new();

    // Sol Menü ve Sayfa Konteynerleri
    private readonly Panel _icerikKonteyneri = new() { Dock = DockStyle.Fill, BackColor = RenkArkaPlan };
    private readonly List<Button> _menuButonlari = new();
    private Control? _sayfaBiletSatis;
    private Control? _sayfaEtkinlikVitrin;
    private Control? _sayfaSalonSeansMusteri;
    private Control? _sayfaYapayZeka;

    // Üst KPI etiketleri
    private readonly Label _lblToplamEtkinlik = new();
    private readonly Label _lblAktifSeans = new();
    private readonly Label _lblSatilanBilet = new();
    private readonly Label _lblToplamCiro = new();

    // Sayfa 1: Bilet Satış, Sahne Koltuk Haritası ve Görsel Bilet Fişi
    private readonly ComboBox _cmbSatisSeans = OlusturKoyuCombo();
    private readonly ComboBox _cmbSatisMusteri = OlusturKoyuCombo();
    private readonly ComboBox _cmbBiletTipi = OlusturKoyuCombo();
    private readonly ComboBox _cmbKampanya = OlusturKoyuCombo();
    private readonly Label _lblKampanyaDurum = new()
    {
        ForeColor = Color.FromArgb(52, 211, 153),
        Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly PictureBox _picSeansAfis = new()
    {
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = RenkGirdi,
        Dock = DockStyle.Fill
    };
    private readonly Label _lblSeansDetayBilgi = new()
    {
        ForeColor = RenkMetinGri,
        Font = new Font("Segoe UI", 9F),
        Dock = DockStyle.Fill
    };
    private readonly TableLayoutPanel _pnlKoltukHaritasi = new()
    {
        AutoScroll = true,
        BackColor = Color.FromArgb(15, 20, 32),
        Padding = new Padding(10)
    };
    private readonly Panel _pnlGorselBiletFisi = new()
    {
        Dock = DockStyle.Fill,
        BackColor = RenkKart
    };
    private readonly DataGridView _gridBiletler = OlusturSinematikGrid();
    private string _secilenKoltukKodu = string.Empty;

    // Sayfa 2: Canlı Film/Tiyatro Afiş Vitrini + CRUD + İnternet API
    private readonly FlowLayoutPanel _flpAfisVitrini = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        WrapContents = false,
        BackColor = Color.FromArgb(14, 19, 31),
        Padding = new Padding(8, 6, 8, 6)
    };
    private readonly PictureBox _picSeciliEtkinlikAfis = new()
    {
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = RenkGirdi,
        Dock = DockStyle.Fill
    };
    private readonly ComboBox _cmbEtkinlikTuruSecim = OlusturKoyuCombo();
    private readonly TextBox _txtEtkinlikBaslik = OlusturKoyuTextBox();
    private readonly TextBox _txtEtkinlikKategori = OlusturKoyuTextBox("Bilim Kurgu / Dram");
    private readonly NumericUpDown _numSure = OlusturKoyuNumeric(15, 400, 120);
    private readonly NumericUpDown _numTabanFiyat = OlusturKoyuNumeric(20, 5000, 180, 2);
    private readonly NumericUpDown _numYasSiniri = OlusturKoyuNumeric(0, 21, 13);
    private readonly NumericUpDown _numPuan = OlusturKoyuNumeric(1, 10, 8, 1, 0.1M);
    private readonly TextBox _txtYonetmenVeyaYazar = OlusturKoyuTextBox();
    private readonly TextBox _txtToplulukAdi = OlusturKoyuTextBox("Şehir Tiyatroları");
    private readonly CheckBox _chkOzellik1 = new() { Text = "3D Format (+40 ₺)", ForeColor = RenkMetinBeyaz, AutoSize = true };
    private readonly CheckBox _chkOzellik2 = new() { Text = "Altyazılı Gösterim", ForeColor = RenkMetinBeyaz, AutoSize = true };
    private readonly TextBox _txtAciklama = new()
    {
        Multiline = true,
        Height = 48,
        BackColor = RenkGirdi,
        ForeColor = RenkMetinBeyaz,
        BorderStyle = BorderStyle.FixedSingle
    };
    private readonly TextBox _txtInternetFilmAra = OlusturKoyuTextBox();
    private readonly ComboBox _cmbInternetSonuclari = OlusturKoyuCombo();
    private readonly DataGridView _gridEtkinlikler = OlusturSinematikGrid();
    private int? _seciliEtkinlikId = null;
    private string _seciliAfisUrl = string.Empty;

    // Sayfa 3: Salon, Seans ve Müşteri CRUD kontrolleri
    private readonly TextBox _txtSalonAdi = OlusturKoyuTextBox();
    private readonly ComboBox _cmbSalonTipi = OlusturKoyuCombo();
    private readonly NumericUpDown _numSiraSayisi = OlusturKoyuNumeric(2, 12, 5);
    private readonly NumericUpDown _numSiraBasiKoltuk = OlusturKoyuNumeric(2, 15, 8);
    private readonly DataGridView _gridSalonlar = OlusturSinematikGrid();

    private readonly ComboBox _cmbSeansEtkinlik = OlusturKoyuCombo();
    private readonly ComboBox _cmbSeansSalon = OlusturKoyuCombo();
    private readonly DateTimePicker _dtpSeansTarihi = new() { Format = DateTimePickerFormat.Short };
    private readonly TextBox _txtSeansSaati = OlusturKoyuTextBox("20:00");
    private readonly DataGridView _gridSeanslar = OlusturSinematikGrid();

    private readonly TextBox _txtMusteriAdSoyad = OlusturKoyuTextBox();
    private readonly TextBox _txtMusteriTelefon = OlusturKoyuTextBox();
    private readonly TextBox _txtMusteriEPosta = OlusturKoyuTextBox();
    private readonly CheckBox _chkMusteriOgrenci = new() { Text = "Öğrenci İndirimi Hakkı Var", ForeColor = RenkAltinAcik, AutoSize = true };
    private readonly DataGridView _gridMusteriler = OlusturSinematikGrid();

    // Sayfa 4: Yapay Zeka Asistanı
    private readonly TextBox _txtAiSoru = new()
    {
        BackColor = RenkGirdi,
        ForeColor = RenkMetinBeyaz,
        BorderStyle = BorderStyle.FixedSingle,
        PlaceholderText = "Örn: Hafta sonu öğrenci bütçesine uygun eğlenceli bir müzikal veya yüksek puanlı bilim kurgu filmi öner..."
    };
    private readonly RichTextBox _rtbAiYanit = new()
    {
        ReadOnly = true,
        BackColor = Color.FromArgb(13, 18, 30),
        ForeColor = Color.FromArgb(226, 232, 240),
        BorderStyle = BorderStyle.None,
        Font = new Font("Consolas", 10.5F)
    };

    public AnaForm()
    {
        Text = "CINE & STAGE PRO — Sinema ve Tiyatro Satış Bileti Otomasyonu";
        Size = new Size(1420, 880);
        MinimumSize = new Size(1220, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);
        BackColor = RenkArkaPlan;
        ForeColor = RenkMetinBeyaz;
        DoubleBuffered = true;

        _txtInternetFilmAra.PlaceholderText = "Film adı yazın (Örn: Gladiator, Interstellar, Avatar, Joker)...";
        _pnlGorselBiletFisi.Paint += PnlGorselBiletFisi_Paint;

        ArayuzuOlustur();
        TumVerileriYenile();
    }

    private void ArayuzuOlustur()
    {
        var kokYerlesim = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = RenkArkaPlan
        };
        kokYerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 245));
        kokYerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 1. SOL SİNEMATİK SIDEBAR MENÜ
        kokYerlesim.Controls.Add(SolMenuyuOlustur(), 0, 0);

        // 2. SAĞ ANA GÖVDE (Üst KPI Bar + Aktif Sayfa Alanı)
        var sagGovde = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(12, 10, 12, 10),
            BackColor = RenkArkaPlan
        };
        sagGovde.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        sagGovde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        sagGovde.Controls.Add(UstIstatistikPaneliniOlustur(), 0, 0);
        sagGovde.Controls.Add(_icerikKonteyneri, 0, 1);

        // Sayfaları hazırla
        _sayfaBiletSatis = BiletSatisSayfasiniOlustur();
        _sayfaEtkinlikVitrin = EtkinlikVitrinSayfasiniOlustur();
        _sayfaSalonSeansMusteri = SalonSeansMusteriSayfasiniOlustur();
        _sayfaYapayZeka = YapayZekaSayfasiniOlustur();

        SayfaGoster(0);

        kokYerlesim.Controls.Add(sagGovde, 1, 0);
        Controls.Add(kokYerlesim);
    }

    private Control SolMenuyuOlustur()
    {
        var sidebar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = RenkSidebar,
            Padding = new Padding(12, 16, 12, 16)
        };

        // Alt bilgi etiketi
        var lblAltDurum = new Label
        {
            Text = "🟢 SQLite + EF Core Aktif\n🌐 Canlı Sinema API Bağlı\n🤖 Hibrit AI Asistan Hazır",
            Dock = DockStyle.Bottom,
            Height = 68,
            ForeColor = Color.FromArgb(100, 210, 160),
            Font = new Font("Segoe UI", 8.5F),
            TextAlign = ContentAlignment.MiddleLeft
        };

        // Menü butonları
        var btn4 = MenuButonuOlustur("🤖  AI Kültür-Sanat Asistanı", 3);
        var btn3 = MenuButonuOlustur("🏛️  Salon, Seans & İzleyici", 2);
        var btn2 = MenuButonuOlustur("🎬  Vizyon & Afiş Vitrini", 1);
        var btn1 = MenuButonuOlustur("🎟️  Gişe & Koltuk Sahnesi", 0);

        // Üst Logo Alanı
        var pnlLogo = new Panel
        {
            Dock = DockStyle.Top,
            Height = 95,
            Padding = new Padding(4, 4, 4, 12)
        };
        pnlLogo.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var altinFirca = new SolidBrush(RenkAltin);
            using var beyazFirca = new SolidBrush(RenkMetinBeyaz);
            using var griFirca = new SolidBrush(RenkMetinGri);
            using var baslikFont = new Font("Segoe UI", 13.5F, FontStyle.Bold);
            using var altFont = new Font("Segoe UI", 8.5F, FontStyle.Regular);

            e.Graphics.FillRectangle(altinFirca, 4, 10, 5, 48);
            e.Graphics.DrawString("🎬 CINE & STAGE", baslikFont, beyazFirca, 14, 8);
            e.Graphics.DrawString("VIP Bilet & Sahne Otomasyonu", altFont, altinFirca, 16, 36);
            using var cizgiPen = new Pen(Color.FromArgb(40, 255, 255, 255), 1);
            e.Graphics.DrawLine(cizgiPen, 4, 72, pnlLogo.Width - 8, 72);
        };

        sidebar.Controls.Add(btn4);
        sidebar.Controls.Add(btn3);
        sidebar.Controls.Add(btn2);
        sidebar.Controls.Add(btn1);
        sidebar.Controls.Add(pnlLogo);
        sidebar.Controls.Add(lblAltDurum);
        return sidebar;
    }

    private Button MenuButonuOlustur(string metin, int sayfaIndeksi)
    {
        var btn = new Button
        {
            Text = metin,
            Dock = DockStyle.Top,
            Height = 52,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            Font = new Font("Segoe UI Semibold", 10F),
            Cursor = Cursors.Hand,
            Tag = sayfaIndeksi
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (_, _) => SayfaGoster(sayfaIndeksi);
        _menuButonlari.Add(btn);
        return btn;
    }

    private void SayfaGoster(int sayfaIndeksi)
    {
        foreach (var btn in _menuButonlari)
        {
            bool aktif = (int)btn.Tag! == sayfaIndeksi;
            btn.BackColor = aktif ? Color.FromArgb(30, 41, 59) : RenkSidebar;
            btn.ForeColor = aktif ? RenkAltinAcik : RenkMetinBeyaz;
            btn.FlatAppearance.BorderSize = aktif ? 1 : 0;
            btn.FlatAppearance.BorderColor = RenkAltin;
        }

        _icerikKonteyneri.Controls.Clear();
        Control? hedef = sayfaIndeksi switch
        {
            0 => _sayfaBiletSatis,
            1 => _sayfaEtkinlikVitrin,
            2 => _sayfaSalonSeansMusteri,
            3 => _sayfaYapayZeka,
            _ => _sayfaBiletSatis
        };

        if (hedef != null)
        {
            hedef.Dock = DockStyle.Fill;
            _icerikKonteyneri.Controls.Add(hedef);
        }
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

        panel.Controls.Add(KpiKartiOlustur("🎬 VİZYON & SAHNE ESERİ", _lblToplamEtkinlik, RenkAltin), 0, 0);
        panel.Controls.Add(KpiKartiOlustur("📅 AKTİF GÖSTERİM SEANSI", _lblAktifSeans, Color.FromArgb(56, 189, 248)), 1, 0);
        panel.Controls.Add(KpiKartiOlustur("🎟️ SATILAN AKTİF BİLET", _lblSatilanBilet, RenkZumrutYesil), 2, 0);
        panel.Controls.Add(KpiKartiOlustur("💎 TOPLAM GİŞE CİROSU", _lblToplamCiro, RenkKadifeKirmizi), 3, 0);

        return panel;
    }

    private static Panel KpiKartiOlustur(string baslik, Label degerLabel, Color vurguRengi)
    {
        var kart = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = RenkKart,
            Margin = new Padding(5, 2, 5, 2),
            Padding = new Padding(16, 10, 14, 8)
        };
        kart.Paint += (_, e) =>
        {
            using var firca = new SolidBrush(vurguRengi);
            e.Graphics.FillRectangle(firca, 0, 0, 5, kart.Height);
            using var cerceve = new Pen(Color.FromArgb(35, 255, 255, 255), 1);
            e.Graphics.DrawRectangle(cerceve, 0, 0, kart.Width - 1, kart.Height - 1);
        };

        var lblBaslik = new Label
        {
            Text = baslik,
            ForeColor = RenkMetinGri,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 20
        };

        degerLabel.Text = "0";
        degerLabel.ForeColor = RenkMetinBeyaz;
        degerLabel.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
        degerLabel.Dock = DockStyle.Fill;
        degerLabel.TextAlign = ContentAlignment.MiddleLeft;

        kart.Controls.Add(degerLabel);
        kart.Controls.Add(lblBaslik);
        return kart;
    }

    // =========================================================================
    // SAYFA 1: GİŞE, KAVİSLİ PARLAK SAHNE VE BARKODLU GÖRSEL BİLET FİŞİ
    // =========================================================================
    private Control BiletSatisSayfasiniOlustur()
    {
        var anaBolme = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = RenkArkaPlan
        };
        anaBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        anaBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));

        // SOL PANEL: Afişli Seans Seçim Kartı + Kavisli Parlak Sahne + Koltuk Matrisi
        var solPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(4)
        };
        solPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 215));
        solPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        solPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // 1. Afişli Seans Seçim Kartı
        var pnlSecimKarti = KoyuKartOlustur();
        var secimYerlesim = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        secimYerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        secimYerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        secimYerlesim.Controls.Add(_picSeansAfis, 0, 0);

        var formGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 5,
            Padding = new Padding(8, 2, 4, 2)
        };
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        formGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        formGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        formGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        formGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        formGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        formGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        _cmbBiletTipi.Items.AddRange(new object[] { BiletTipi.Tam, BiletTipi.Ogrenci, BiletTipi.VIP });
        _cmbBiletTipi.SelectedIndex = 0;

        _cmbKampanya.Items.Clear();
        foreach (var strateji in _indirimYoneticisi.TumStratejileriGetir())
            _cmbKampanya.Items.Add(new KampanyaSecimElemani(strateji));
        if (_cmbKampanya.Items.Count > 0)
            _cmbKampanya.SelectedIndex = 0;

        _cmbSatisSeans.SelectedIndexChanged += async (_, _) =>
        {
            _secilenKoltukKodu = string.Empty;
            KoltukHaritasiniCiz();
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
            await SeansAfisiniGuncelleAsync();
        };
        _cmbBiletTipi.SelectedIndexChanged += (_, _) =>
        {
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
        };
        _cmbKampanya.SelectedIndexChanged += (_, _) =>
        {
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
        };
        _cmbSatisMusteri.SelectedIndexChanged += (_, _) =>
        {
            if (_cmbSatisMusteri.SelectedItem is MusteriSecimElemani m)
            {
                _cmbBiletTipi.SelectedItem = m.Musteri.OgrenciMi ? BiletTipi.Ogrenci : BiletTipi.Tam;
            }
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
        };

        var btnBiletKes = ButonOlustur("🎟️ BİLETİ KES VE ONAYLA", RenkAltin, Color.FromArgb(15, 23, 42));
        btnBiletKes.Click += BtnBiletKes_Click;

        formGrid.Controls.Add(Etiket("Seans / Eser:", true), 0, 0);
        formGrid.Controls.Add(_cmbSatisSeans, 1, 0);
        formGrid.SetColumnSpan(_cmbSatisSeans, 3);
        _cmbSatisSeans.Dock = DockStyle.Fill;

        formGrid.Controls.Add(Etiket("İzleyici:"), 0, 1);
        formGrid.Controls.Add(_cmbSatisMusteri, 1, 1);
        _cmbSatisMusteri.Dock = DockStyle.Fill;

        formGrid.Controls.Add(Etiket("Bilet Türü:"), 2, 1);
        formGrid.Controls.Add(_cmbBiletTipi, 3, 1);
        _cmbBiletTipi.Dock = DockStyle.Fill;

        formGrid.Controls.Add(Etiket("Kampanya:", true), 0, 2);
        formGrid.Controls.Add(_cmbKampanya, 1, 2);
        _cmbKampanya.Dock = DockStyle.Fill;

        formGrid.Controls.Add(_lblKampanyaDurum, 2, 2);
        formGrid.SetColumnSpan(_lblKampanyaDurum, 2);

        formGrid.Controls.Add(_lblSeansDetayBilgi, 0, 3);
        formGrid.SetColumnSpan(_lblSeansDetayBilgi, 4);

        formGrid.Controls.Add(btnBiletKes, 0, 4);
        formGrid.SetColumnSpan(btnBiletKes, 4);

        secimYerlesim.Controls.Add(formGrid, 1, 0);
        pnlSecimKarti.Controls.Add(secimYerlesim);
        solPanel.Controls.Add(pnlSecimKarti, 0, 0);

        // 2. KAVİSLİ PARLAK SİNEMA PERDESİ / TİYATRO SAHNESİ (GDI+ Custom Paint)
        var pnlPerde = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(15, 20, 32) };
        pnlPerde.Paint += PnlPerde_Paint;
        solPanel.Controls.Add(pnlPerde, 0, 1);

        // 3. KOLTUK HARİTASI ALANI
        _pnlKoltukHaritasi.Dock = DockStyle.Fill;
        solPanel.Controls.Add(_pnlKoltukHaritasi, 0, 2);

        // SAĞ PANEL: Canlı Barkodlu Görsel Bilet Fişi + Satılan Biletler Tablosu
        var sagPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(4)
        };
        sagPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 215));
        sagPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sagPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

        sagPanel.Controls.Add(_pnlGorselBiletFisi, 0, 0);

        var pnlBiletTabloKarti = KoyuKartOlustur("SATILAN BİLETLER VE GİŞE HAREKETLERİ");
        pnlBiletTabloKarti.Controls.Add(_gridBiletler);
        _gridBiletler.BringToFront();
        sagPanel.Controls.Add(pnlBiletTabloKarti, 0, 1);

        var altButonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(2)
        };

        var btnBiletIptal = ButonOlustur("❌ Seçili Bileti İptal Et", RenkKadifeKirmizi);
        btnBiletIptal.Width = 185;
        btnBiletIptal.Click += BtnBiletIptal_Click;

        var btnCsvRapor = ButonOlustur("📄 Gişe Raporunu İndir (.CSV)", RenkSafirMavi);
        btnCsvRapor.Width = 225;
        btnCsvRapor.Click += BtnCsvRapor_Click;

        altButonBar.Controls.Add(btnBiletIptal);
        altButonBar.Controls.Add(btnCsvRapor);
        sagPanel.Controls.Add(altButonBar, 0, 2);

        anaBolme.Controls.Add(solPanel, 0, 0);
        anaBolme.Controls.Add(sagPanel, 1, 0);
        return anaBolme;
    }

    /// <summary>
    /// Sinema salonu kavisli parlak perde ve sahne ışığı çizimi.
    /// </summary>
    private static void PnlPerde_Paint(object? sender, PaintEventArgs e)
    {
        if (sender is not Panel p) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int w = p.Width;
        int h = p.Height;

        // Sahne ışık hüzmesi
        using (var isikFirca = new LinearGradientBrush(
            new Rectangle(40, 4, Math.Max(10, w - 80), h),
            Color.FromArgb(55, 245, 158, 11),
            Color.FromArgb(0, 15, 20, 32),
            LinearGradientMode.Vertical))
        {
            g.FillPolygon(isikFirca, new[]
            {
                new Point(60, 10),
                new Point(w - 60, 10),
                new Point(w - 15, h),
                new Point(15, h)
            });
        }

        // Kavisli altın/beyaz parlak perde yayı
        using (var perdeGolge = new Pen(Color.FromArgb(90, 245, 158, 11), 6))
        using (var perdeCizgi = new Pen(Color.FromArgb(251, 191, 36), 2.5F))
        {
            var rect = new Rectangle(50, 6, Math.Max(20, w - 100), 34);
            g.DrawArc(perdeGolge, rect, 180, 180);
            g.DrawArc(perdeCizgi, rect, 180, 180);
        }

        using var font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        using var yaziFirca = new SolidBrush(Color.FromArgb(226, 232, 240));
        var sf = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString("🎬  S İ N E M A   P E R D E S İ   &   T İ Y A T R O   S A H N E S İ  🎭   (Yeşil: Boş  |  Sarı: Seçili  |  Kırmızı: Dolu)",
            font, yaziFirca, new RectangleF(0, 26, w, 24), sf);
    }

    /// <summary>
    /// Sağ üstte gerçek barkodlu, koparılabilir tırtıklı VIP Sinema/Tiyatro Bilet Fişi çizer.
    /// </summary>
    private void PnlGorselBiletFisi_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int w = _pnlGorselBiletFisi.Width;
        int h = _pnlGorselBiletFisi.Height;
        if (w < 100 || h < 80) return;

        var seans = (_cmbSatisSeans.SelectedItem as SeansSecimElemani)?.Seans;
        var musteri = (_cmbSatisMusteri.SelectedItem as MusteriSecimElemani)?.Musteri;
        var biletTipi = (BiletTipi)(_cmbBiletTipi.SelectedItem ?? BiletTipi.Tam);
        var indirimSonucu = AktifIndirimSonucunuHesapla(seans, musteri, biletTipi);
        decimal tutar = indirimSonucu?.SonTutar ?? 0m;
        bool tiyatroMu = seans?.Etkinlik is TiyatroOyunu;

        // Bilet dış gövdesi
        var biletRect = new Rectangle(8, 6, w - 16, h - 12);
        using (var bgBrush = new LinearGradientBrush(
            biletRect,
            Color.FromArgb(30, 41, 59),
            Color.FromArgb(17, 24, 39),
            LinearGradientMode.Horizontal))
        {
            g.FillRectangle(bgBrush, biletRect);
        }

        // Üst altın/kadife başlık şeridi
        Color seritRenk = tiyatroMu ? RenkKadifeKirmizi : RenkAltin;
        using (var seritBrush = new SolidBrush(seritRenk))
        {
            g.FillRectangle(seritBrush, 8, 6, w - 16, 32);
        }

        using (var baslikFont = new Font("Segoe UI", 9.5F, FontStyle.Bold))
        using (var baslikBrush = new SolidBrush(tiyatroMu ? Color.White : Color.FromArgb(15, 23, 42)))
        {
            string ustBaslik = tiyatroMu
                ? "🎭 VIP TİYATRO & SAHNE BİLETİ — ÖNİZLEME"
                : "🎬 VIP SİNEMA & IMAX BİLETİ — ÖNİZLEME";
            g.DrawString(ustBaslik, baslikFont, baslikBrush, 18, 13);
        }

        // Bilet çerçevesi
        using (var cercevePen = new Pen(Color.FromArgb(110, seritRenk), 1.5F))
        {
            g.DrawRectangle(cercevePen, biletRect);
        }

        // Sağ koparılabilir koçan ayırıcı kesikli çizgi ve yarım daire çentikler
        int kocanX = w - 155;
        using (var kesikliPen = new Pen(Color.FromArgb(120, 148, 163, 184), 1.5F) { DashStyle = DashStyle.Dash })
        {
            g.DrawLine(kesikliPen, kocanX, 38, kocanX, h - 8);
        }
        using (var oyukBrush = new SolidBrush(RenkArkaPlan))
        {
            g.FillEllipse(oyukBrush, kocanX - 10, -4, 20, 20);
            g.FillEllipse(oyukBrush, kocanX - 10, h - 16, 20, 20);
        }

        // Sol Ana Bilet Bilgileri
        string eserAdi = seans?.Etkinlik?.Baslik ?? "Seans Seçilmedi";
        string salonAdi = seans?.Salon?.SalonAdi ?? "-";
        string tarihSaat = seans != null ? $"{seans.SeansTarihi:dd.MM.yyyy} • {seans.SeansSaati}" : "-";
        string izleyiciAdi = musteri?.AdSoyad ?? "-";

        using var eserFont = new Font("Segoe UI", 13F, FontStyle.Bold);
        using var etiketFont = new Font("Segoe UI", 8.5F, FontStyle.Regular);
        using var degerFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        using var beyazBrush = new SolidBrush(RenkMetinBeyaz);
        using var griBrush = new SolidBrush(RenkMetinGri);
        using var altinBrush = new SolidBrush(RenkAltinAcik);

        g.DrawString(eserAdi, eserFont, beyazBrush, new RectangleF(18, 46, kocanX - 28, 30));

        g.DrawString("SALON / SAHNE", etiketFont, griBrush, 18, 82);
        g.DrawString(salonAdi, degerFont, beyazBrush, 18, 98);

        g.DrawString("TARİH & SEANS", etiketFont, griBrush, 210, 82);
        g.DrawString(tarihSaat, degerFont, altinBrush, 210, 98);

        g.DrawString("İZLEYİCİ", etiketFont, griBrush, 18, 128);
        g.DrawString(izleyiciAdi, degerFont, beyazBrush, 18, 144);

        g.DrawString("BİLET TÜRÜ", etiketFont, griBrush, 210, 128);
        g.DrawString($"{biletTipi} Bilet", degerFont, beyazBrush, 210, 144);

        // Alt Kampanya / İndirim Şeridi (Strategy Pattern çıktısı)
        if (indirimSonucu != null)
        {
            using var kampanyaFont = new Font("Segoe UI", 8.2F, FontStyle.Bold);
            using var kampanyaBrush = new SolidBrush(indirimSonucu.KampanyaUygulandiMi ? Color.FromArgb(52, 211, 153) : RenkMetinGri);
            string kampanyaSatiri = indirimSonucu.KampanyaUygulandiMi
                ? $"🏷️ {indirimSonucu.UygulananKampanya}  •  -{indirimSonucu.IndirimTutari:C2} İndirim"
                : "🏷️ Standart Tarife (Kampanya Uygulanmadı)";
            g.DrawString(kampanyaSatiri, kampanyaFont, kampanyaBrush, new RectangleF(18, 174, kocanX - 28, 20));
        }

        // Sağ Koçan: Seçili Koltuk Rozeti, Fiyat ve Barkod
        string koltukMetni = string.IsNullOrWhiteSpace(_secilenKoltukKodu) ? "SEÇİN" : _secilenKoltukKodu;
        var koltukKutusu = new Rectangle(kocanX + 18, 44, 118, 48);
        using (var koltukFirca = new SolidBrush(string.IsNullOrWhiteSpace(_secilenKoltukKodu)
            ? Color.FromArgb(51, 65, 85)
            : RenkZumrutYesil))
        {
            g.FillRectangle(koltukFirca, koltukKutusu);
        }

        var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var koltukBaslikFont = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        using var koltukNoFont = new Font("Segoe UI", 15F, FontStyle.Bold);
        g.DrawString("KOLTUK NO", koltukBaslikFont, beyazBrush, new RectangleF(kocanX + 18, 46, 118, 15), sfCenter);
        g.DrawString(koltukMetni, koltukNoFont, beyazBrush, new RectangleF(kocanX + 18, 59, 118, 32), sfCenter);

        // Fiyat (İndirim varsa üstü çizili baz fiyat + yeni indirimli fiyat)
        if (indirimSonucu != null && indirimSonucu.KampanyaUygulandiMi)
        {
            using var ustuCiziliFont = new Font("Segoe UI", 8.5F, FontStyle.Strikeout);
            using var fiyatFont = new Font("Segoe UI", 13F, FontStyle.Bold);
            g.DrawString($"{indirimSonucu.BazFiyat:C2}", ustuCiziliFont, griBrush, new RectangleF(kocanX + 12, 95, 130, 16), sfCenter);
            g.DrawString($"{tutar:C2}", fiyatFont, altinBrush, new RectangleF(kocanX + 12, 110, 130, 24), sfCenter);
        }
        else
        {
            using var fiyatFont = new Font("Segoe UI", 13.5F, FontStyle.Bold);
            g.DrawString($"{tutar:C2}", fiyatFont, altinBrush, new RectangleF(kocanX + 12, 102, 130, 28), sfCenter);
        }

        // Barkod Çizimi
        int barkodX = kocanX + 20;
        int barkodY = 140;
        int[] cizgiKalinliklari = { 3, 1, 2, 1, 3, 2, 1, 1, 3, 1, 2, 3, 1, 2, 1, 3, 2, 1, 2, 3 };
        int cx = barkodX;
        foreach (int kalinlik in cizgiKalinliklari)
        {
            g.FillRectangle(beyazBrush, cx, barkodY, kalinlik, 30);
            cx += kalinlik + 3;
        }

        using var barkodKodFont = new Font("Consolas", 7.5F);
        g.DrawString("CINE-STAGE-2026", barkodKodFont, griBrush, new RectangleF(kocanX + 12, 174, 130, 16), sfCenter);
    }

    private IndirimSonucu? AktifIndirimSonucunuHesapla(Seans? seans, Musteri? musteri, BiletTipi biletTipi)
    {
        if (seans?.Etkinlik == null)
            return null;

        var seciliStrateji = (_cmbKampanya.SelectedItem as KampanyaSecimElemani)?.Strateji;
        if (seciliStrateji != null)
            _indirimYoneticisi.StratejiBelirle(seciliStrateji);

        decimal bazFiyat = seans.Etkinlik.FiyatHesapla(biletTipi);
        return _indirimYoneticisi.Hesapla(bazFiyat, seans, musteri, biletTipi);
    }

    private void KampanyaDurumunuGuncelle()
    {
        var seans = (_cmbSatisSeans.SelectedItem as SeansSecimElemani)?.Seans;
        var musteri = (_cmbSatisMusteri.SelectedItem as MusteriSecimElemani)?.Musteri;
        var biletTipi = (BiletTipi)(_cmbBiletTipi.SelectedItem ?? BiletTipi.Tam);
        var sonuc = AktifIndirimSonucunuHesapla(seans, musteri, biletTipi);

        if (sonuc == null)
        {
            _lblKampanyaDurum.Text = string.Empty;
            return;
        }

        _lblKampanyaDurum.ForeColor = sonuc.KampanyaUygulandiMi
            ? Color.FromArgb(52, 211, 153)
            : Color.FromArgb(251, 191, 36);
        _lblKampanyaDurum.Text = sonuc.BilgilendirmeNotu;
    }

    // =========================================================================
    // SAYFA 2: CANLI AFİŞ VİTRİNİ (NETFLIX TARZI POSTER KARTLARI) + CRUD + API
    // =========================================================================
    private Control EtkinlikVitrinSayfasiniOlustur()
    {
        var anaYerlesim = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            BackColor = RenkArkaPlan
        };
        anaYerlesim.RowStyles.Add(new RowStyle(SizeType.Absolute, 265));
        anaYerlesim.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // 1. ÜST BÖLÜM: CANLI FİLM & TİYATRO AFİŞ VİTRİNİ
        var pnlVitrinKarti = KoyuKartOlustur("🍿 VİZYONDAKİ FİLMLER & SAHNEDEKİ TİYATRO OYUNLARI (Seçmek İçin Afişe Tıklayın)");
        pnlVitrinKarti.Controls.Add(_flpAfisVitrini);
        _flpAfisVitrini.BringToFront();
        anaYerlesim.Controls.Add(pnlVitrinKarti, 0, 0);

        // 2. ALT BÖLÜM: SOLDA POSTERLİ CRUD FORMU, SAĞDA CANLI WEB API & LİSTE
        var altBolme = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        altBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 535));
        altBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // SOL: Büyük Poster Önizleme + CRUD Formu
        var pnlFormKarti = KoyuKartOlustur("ESER DETAYLARI VE DÜZENLEME (OOP Kalıtım: SinemaFilmi & TiyatroOyunu)");
        var solIcBolme = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        solIcBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        solIcBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        solIcBolme.Controls.Add(_picSeciliEtkinlikAfis, 0, 0);

        var flp = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 10,
            Padding = new Padding(8, 0, 0, 0)
        };
        flp.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        flp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _cmbEtkinlikTuruSecim.Items.AddRange(new object[] { "Sinema Filmi", "Tiyatro Oyunu" });
        _cmbEtkinlikTuruSecim.SelectedIndex = 0;
        _cmbEtkinlikTuruSecim.SelectedIndexChanged += (_, _) =>
        {
            bool sinemaMi = _cmbEtkinlikTuruSecim.SelectedIndex == 0;
            _chkOzellik1.Text = sinemaMi ? "3D (+40 ₺)" : "Müzikal (+60 ₺)";
            _chkOzellik2.Text = sinemaMi ? "Altyazılı" : "2 Perde";
            _txtToplulukAdi.Enabled = !sinemaMi;
        };

        SatirEkle(flp, 0, "Kategori:", _cmbEtkinlikTuruSecim);
        SatirEkle(flp, 1, "Eser Başlığı:", _txtEtkinlikBaslik);
        SatirEkle(flp, 2, "Tür:", _txtEtkinlikKategori);

        // Süre ve Fiyat aynı satırda
        var pnlSureFiyat = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        pnlSureFiyat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        pnlSureFiyat.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 55));
        pnlSureFiyat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        pnlSureFiyat.Controls.Add(_numSure, 0, 0);
        pnlSureFiyat.Controls.Add(Etiket("Fiyat ₺:"), 1, 0);
        pnlSureFiyat.Controls.Add(_numTabanFiyat, 2, 0);
        SatirEkle(flp, 3, "Süre (dk):", pnlSureFiyat);

        // Yaş sınırı ve Puan aynı satırda
        var pnlYasPuan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        pnlYasPuan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        pnlYasPuan.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 55));
        pnlYasPuan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        pnlYasPuan.Controls.Add(_numYasSiniri, 0, 0);
        pnlYasPuan.Controls.Add(Etiket("Puan:"), 1, 0);
        pnlYasPuan.Controls.Add(_numPuan, 2, 0);
        SatirEkle(flp, 4, "Yaş Sınırı:", pnlYasPuan);

        SatirEkle(flp, 5, "Yön. / Yazar:", _txtYonetmenVeyaYazar);
        SatirEkle(flp, 6, "Topluluk:", _txtToplulukAdi);

        var pnlCheckler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        pnlCheckler.Controls.AddRange(new Control[] { _chkOzellik1, _chkOzellik2 });
        SatirEkle(flp, 7, "Özellikler:", pnlCheckler);

        SatirEkle(flp, 8, "Konu Özeti:", _txtAciklama);

        var pnlButonlar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var btnEkle = ButonOlustur("➕ Yeni Kaydet", RenkZumrutYesil);
        btnEkle.Width = 115;
        btnEkle.Click += BtnEtkinlikEkle_Click;

        var btnGuncelle = ButonOlustur("✏️ Güncelle", RenkSafirMavi);
        btnGuncelle.Width = 110;
        btnGuncelle.Click += BtnEtkinlikGuncelle_Click;

        var btnSil = ButonOlustur("🗑️ Sil", RenkKadifeKirmizi);
        btnSil.Width = 95;
        btnSil.Click += BtnEtkinlikSil_Click;

        pnlButonlar.Controls.AddRange(new Control[] { btnEkle, btnGuncelle, btnSil });
        flp.Controls.Add(pnlButonlar, 0, 9);
        flp.SetColumnSpan(pnlButonlar, 2);

        solIcBolme.Controls.Add(flp, 1, 0);
        pnlFormKarti.Controls.Add(solIcBolme);
        solIcBolme.BringToFront();

        // SAĞ: İnternet Katalog API + Tablo
        var sagBolum = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1
        };
        sagBolum.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        sagBolum.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var pnlApiKarti = KoyuKartOlustur("🌐 MERKEZİ İNTERNET KATALOĞUNDAN CANLI FİLM & AFİŞ ÇEK (iTunes Türkiye Web API)");
        var tblApi = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 3
        };
        tblApi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        tblApi.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
        tblApi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        tblApi.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tblApi.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var btnInternetAra = ButonOlustur("🔎 İnternetten Ara", RenkMor);
        btnInternetAra.Click += BtnInternetAra_Click;

        var btnVizyonPaketiCek = ButonOlustur("🌐 Popüler Vizyonu Tek Tıkla Çek (+Seans)", RenkAltin, Color.FromArgb(15, 23, 42));
        btnVizyonPaketiCek.Click += BtnVizyonPaketiCek_Click;

        _cmbInternetSonuclari.SelectedIndexChanged += CmbInternetSonuclari_SelectedIndexChanged;

        var btnSecileniKaydet = ButonOlustur("📥 Seçili Filmi & Afişini Veritabanına Ekle", RenkSafirMavi);
        btnSecileniKaydet.Click += BtnSecileniDirektKaydet_Click;

        _txtInternetFilmAra.Dock = DockStyle.Fill;
        _cmbInternetSonuclari.Dock = DockStyle.Fill;

        tblApi.Controls.Add(_txtInternetFilmAra, 0, 0);
        tblApi.Controls.Add(btnInternetAra, 1, 0);
        tblApi.Controls.Add(btnVizyonPaketiCek, 2, 0);

        tblApi.Controls.Add(_cmbInternetSonuclari, 0, 1);
        tblApi.SetColumnSpan(_cmbInternetSonuclari, 2);
        tblApi.Controls.Add(btnSecileniKaydet, 2, 1);

        pnlApiKarti.Controls.Add(tblApi);
        tblApi.BringToFront();

        var pnlListeKarti = KoyuKartOlustur("KAYITLI SİNEMA FİLMLERİ VE TİYATRO OYUNLARI TABLOSU");
        _gridEtkinlikler.SelectionChanged += GridEtkinlikler_SelectionChanged;
        pnlListeKarti.Controls.Add(_gridEtkinlikler);
        _gridEtkinlikler.BringToFront();

        sagBolum.Controls.Add(pnlApiKarti, 0, 0);
        sagBolum.Controls.Add(pnlListeKarti, 0, 1);

        altBolme.Controls.Add(pnlFormKarti, 0, 0);
        altBolme.Controls.Add(sagBolum, 1, 0);

        anaYerlesim.Controls.Add(altBolme, 0, 1);
        return anaYerlesim;
    }

    // =========================================================================
    // SAYFA 3: SALON, SEANS VE MÜŞTERİ YÖNETİMİ (CRUD)
    // =========================================================================
    private Control SalonSeansMusteriSayfasiniOlustur()
    {
        var ucluBolme = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = RenkArkaPlan
        };
        ucluBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3F));
        ucluBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3F));
        ucluBolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4F));

        // 1. SALONLAR
        var grpSalon = KoyuKartOlustur("🏛️ 1. SALON & SAHNE YÖNETİMİ");
        var tblSalon = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 6, ColumnCount = 2 };
        tblSalon.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        tblSalon.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) tblSalon.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        tblSalon.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        tblSalon.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _cmbSalonTipi.Items.AddRange(new object[] { "Sinema Salonu", "IMAX Sinema Salonu", "Tiyatro Sahnesi", "Oda Tiyatrosu" });
        _cmbSalonTipi.SelectedIndex = 0;

        SatirEkle(tblSalon, 0, "Salon Adı:", _txtSalonAdi);
        SatirEkle(tblSalon, 1, "Salon Tipi:", _cmbSalonTipi);
        SatirEkle(tblSalon, 2, "Sıra Sayısı:", _numSiraSayisi);
        SatirEkle(tblSalon, 3, "Sıra Başı Koltuk:", _numSiraBasiKoltuk);

        var btnSalonEkle = ButonOlustur("➕ Yeni Salon Ekle", RenkZumrutYesil);
        btnSalonEkle.Click += BtnSalonEkle_Click;
        tblSalon.Controls.Add(btnSalonEkle, 0, 4);
        tblSalon.SetColumnSpan(btnSalonEkle, 2);

        tblSalon.Controls.Add(_gridSalonlar, 0, 5);
        tblSalon.SetColumnSpan(_gridSalonlar, 2);
        grpSalon.Controls.Add(tblSalon);
        tblSalon.BringToFront();

        // 2. SEANSLAR
        var grpSeans = KoyuKartOlustur("📅 2. SEANS & GÖSTERİM PLANLAMA");
        var tblSeans = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 6, ColumnCount = 2 };
        tblSeans.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        tblSeans.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) tblSeans.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        tblSeans.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        tblSeans.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        SatirEkle(tblSeans, 0, "Etkinlik:", _cmbSeansEtkinlik);
        SatirEkle(tblSeans, 1, "Salon:", _cmbSeansSalon);
        SatirEkle(tblSeans, 2, "Tarih:", _dtpSeansTarihi);
        SatirEkle(tblSeans, 3, "Saat (SS:DD):", _txtSeansSaati);

        var pnlSeansBtn = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var btnSeansEkle = ButonOlustur("➕ Seans Aç", RenkSafirMavi);
        btnSeansEkle.Width = 140;
        btnSeansEkle.Click += BtnSeansEkle_Click;

        var btnSeansSil = ButonOlustur("🗑️ Seansı Sil", RenkKadifeKirmizi);
        btnSeansSil.Width = 130;
        btnSeansSil.Click += BtnSeansSil_Click;

        pnlSeansBtn.Controls.AddRange(new Control[] { btnSeansEkle, btnSeansSil });
        tblSeans.Controls.Add(pnlSeansBtn, 0, 4);
        tblSeans.SetColumnSpan(pnlSeansBtn, 2);

        tblSeans.Controls.Add(_gridSeanslar, 0, 5);
        tblSeans.SetColumnSpan(_gridSeanslar, 2);
        grpSeans.Controls.Add(tblSeans);
        tblSeans.BringToFront();

        // 3. MÜŞTERİLER
        var grpMusteri = KoyuKartOlustur("👥 3. İZLEYİCİ / MÜŞTERİ KAYITLARI");
        var tblMusteri = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 6, ColumnCount = 2 };
        tblMusteri.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        tblMusteri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) tblMusteri.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        tblMusteri.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        tblMusteri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        SatirEkle(tblMusteri, 0, "Ad Soyad:", _txtMusteriAdSoyad);
        SatirEkle(tblMusteri, 1, "Telefon:", _txtMusteriTelefon);
        SatirEkle(tblMusteri, 2, "E-Posta:", _txtMusteriEPosta);
        SatirEkle(tblMusteri, 3, "İndirim:", _chkMusteriOgrenci);

        var btnMusteriEkle = ButonOlustur("➕ İzleyici Kaydet", RenkAltin, Color.FromArgb(15, 23, 42));
        btnMusteriEkle.Click += BtnMusteriEkle_Click;
        tblMusteri.Controls.Add(btnMusteriEkle, 0, 4);
        tblMusteri.SetColumnSpan(btnMusteriEkle, 2);

        tblMusteri.Controls.Add(_gridMusteriler, 0, 5);
        tblMusteri.SetColumnSpan(_gridMusteriler, 2);
        grpMusteri.Controls.Add(tblMusteri);
        tblMusteri.BringToFront();

        ucluBolme.Controls.Add(grpSalon, 0, 0);
        ucluBolme.Controls.Add(grpSeans, 1, 0);
        ucluBolme.Controls.Add(grpMusteri, 2, 0);
        return ucluBolme;
    }

    // =========================================================================
    // SAYFA 4: YAPAY ZEKA KÜLTÜR-SANAT ASİSTANI
    // =========================================================================
    private Control YapayZekaSayfasiniOlustur()
    {
        var pnl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            BackColor = RenkArkaPlan
        };
        pnl.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        pnl.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        pnl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var grpSoru = KoyuKartOlustur("🤖 DOĞAL DİL İLE SİNEMA & TİYATRO ÖNERİ ASİSTANI (Google Gemini API + Yerel Akıllı Öneri Motoru)");
        var soruYerlesim = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        soruYerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        soruYerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));

        _txtAiSoru.Dock = DockStyle.Fill;
        _txtAiSoru.Font = new Font("Segoe UI", 11F);

        var btnAiSor = ButonOlustur("✨ Yapay Zekaya Sor", RenkAltin, Color.FromArgb(15, 23, 42));
        btnAiSor.Click += async (_, _) => await AiOneriCalistirAsync(_txtAiSoru.Text);

        soruYerlesim.Controls.Add(_txtAiSoru, 0, 0);
        soruYerlesim.Controls.Add(btnAiSor, 1, 0);
        grpSoru.Controls.Add(soruYerlesim);
        soruYerlesim.BringToFront();

        var flpHazir = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var btnSenaryo1 = ButonOlustur("🎭 Öğrenci bütçesine uygun müzikal / tiyatro öner", RenkKartAcik);
        btnSenaryo1.Width = 285;
        btnSenaryo1.Click += async (_, _) =>
        {
            _txtAiSoru.Text = "Öğrenci bütçesine uygun eğlenceli bir müzikal veya komedi tiyatro oyunu arıyorum";
            await AiOneriCalistirAsync(_txtAiSoru.Text);
        };

        var btnSenaryo2 = ButonOlustur("🎬 Bilim kurgu ve 3D IMAX sinema filmi öner", RenkKartAcik);
        btnSenaryo2.Width = 275;
        btnSenaryo2.Click += async (_, _) =>
        {
            _txtAiSoru.Text = "Görsel efektleri güçlü 3D bilim kurgu ve macera sinema filmi öner";
            await AiOneriCalistirAsync(_txtAiSoru.Text);
        };

        var btnSenaryo3 = ButonOlustur("👨‍👩‍👧 Hafta sonu aileye uygun etkinlik", RenkKartAcik);
        btnSenaryo3.Width = 250;
        btnSenaryo3.Click += async (_, _) =>
        {
            _txtAiSoru.Text = "Hafta sonu ailece çocuklarla izlenebilecek kısa ve neşeli animasyon veya oyun öner";
            await AiOneriCalistirAsync(_txtAiSoru.Text);
        };

        var btnGiseAnaliz = ButonOlustur("📊 Tüm Seansların AI Gişe Doluluk Raporu", RenkZumrutYesil);
        btnGiseAnaliz.Width = 275;
        btnGiseAnaliz.Click += BtnGiseAnaliz_Click;

        flpHazir.Controls.AddRange(new Control[] { btnSenaryo1, btnSenaryo2, btnSenaryo3, btnGiseAnaliz });

        var pnlYanitKarti = KoyuKartOlustur("YAPAY ZEKA ANALİZ VE ÖNERİ ÇIKTISI");
        _rtbAiYanit.Dock = DockStyle.Fill;
        pnlYanitKarti.Controls.Add(_rtbAiYanit);
        _rtbAiYanit.BringToFront();

        pnl.Controls.Add(grpSoru, 0, 0);
        pnl.Controls.Add(flpHazir, 0, 1);
        pnl.Controls.Add(pnlYanitKarti, 0, 2);
        return pnl;
    }

    // =========================================================================
    // VERİ YÜKLEME, CANLI AFİŞ VİTRİNİ VE KOLTUK MATRİSİ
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

            var aktifBiletler = biletler.Where(b => !b.IptalEdildiMi).ToList();
            _lblToplamEtkinlik.Text = $"{etkinlikler.Count} Eser";
            _lblAktifSeans.Text = $"{seanslar.Count} Seans";
            _lblSatilanBilet.Text = $"{aktifBiletler.Count} Bilet";
            _lblToplamCiro.Text = $"{aktifBiletler.Sum(b => b.OdenenTutar):C2}";

            // Satış Sekmesi Seanslar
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

            // Biletler Tablosu
            _gridBiletler.DataSource = biletler.Select(b => new
            {
                b.Id,
                Kod = b.BiletKodu,
                Etkinlik = b.Seans?.Etkinlik?.Baslik ?? "-",
                Salon = b.Seans?.Salon?.SalonAdi ?? "-",
                Seans = $"{b.Seans?.SeansTarihi:dd.MM.yyyy} {b.Seans?.SeansSaati}",
                Koltuk = b.KoltukNo,
                Musteri = b.Musteri?.AdSoyad ?? "-",
                Tip = b.BiletTipi.ToString(),
                Kampanya = b.UygulananKampanya,
                Tutar = $"{b.OdenenTutar:C2}",
                Durum = b.IptalEdildiMi ? "İPTAL" : "AKTİF"
            }).ToList();

            // Etkinlikler Tablosu
            _gridEtkinlikler.DataSource = etkinlikler.Select(e => new
            {
                e.Id,
                Kategori = e.EtkinlikKategoriAdi,
                e.Baslik,
                e.Tur,
                Sure = $"{e.SureDakika} dk",
                Tam = $"{e.FiyatHesapla(BiletTipi.Tam):C2}",
                Ogrenci = $"{e.FiyatHesapla(BiletTipi.Ogrenci):C2}",
                VIP = $"{e.FiyatHesapla(BiletTipi.VIP):C2}",
                Puan = $"★ {e.Puan:F1}"
            }).ToList();

            // Salon, Seans, Müşteri Tabloları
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
                Dolu = s.Biletler.Count(b => !b.IptalEdildiMi)
            }).ToList();

            _gridMusteriler.DataSource = musteriler.Select(m => new
            {
                m.Id,
                m.AdSoyad,
                m.Telefon,
                Tip = m.OgrenciMi ? "Öğrenci" : "Tam",
                Puan = m.SadakatPuani
            }).ToList();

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
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
            _ = SeansAfisiniGuncelleAsync();
            _ = AfisVitrininiOlusturAsync(etkinlikler);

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

    private async Task SeansAfisiniGuncelleAsync()
    {
        if (_cmbSatisSeans.SelectedItem is not SeansSecimElemani secili || secili.Seans.Etkinlik == null)
            return;

        var etk = secili.Seans.Etkinlik;
        int dolu = secili.Seans.Biletler.Count(b => !b.IptalEdildiMi);
        int kapasite = secili.Seans.Salon?.ToplamKapasite ?? 0;

        _lblSeansDetayBilgi.Text =
            $"★ {etk.Puan:F1}/10  |  {etk.EtkinlikKategoriAdi} ({etk.Tur} • {etk.SureDakika} dk)  |  Doluluk: {dolu}/{kapasite} Koltuk\n" +
            $"Tam: {etk.FiyatHesapla(BiletTipi.Tam):C2}   •   Öğrenci: {etk.FiyatHesapla(BiletTipi.Ogrenci):C2}   •   VIP: {etk.FiyatHesapla(BiletTipi.VIP):C2}";

        _picSeansAfis.Image = await _vizyonApi.EtkinlikAfisiGetirAsync(etk, 140, 195);
    }

    /// <summary>
    /// Sayfa 2'nin üst kısmındaki Netflix / Paribu Cineverse tarzı afişli poster vitrinini oluşturur.
    /// </summary>
    private async Task AfisVitrininiOlusturAsync(List<Etkinlik> etkinlikler)
    {
        _flpAfisVitrini.SuspendLayout();
        _flpAfisVitrini.Controls.Clear();

        var kartEslestirmeleri = new List<(Etkinlik Etkinlik, PictureBox Pic)>();

        foreach (var etk in etkinlikler)
        {
            bool tiyatroMu = etk is TiyatroOyunu;
            var kart = new Panel
            {
                Width = 152,
                Height = 212,
                Margin = new Padding(6, 2, 6, 2),
                BackColor = RenkKartAcik,
                Cursor = Cursors.Hand,
                Padding = new Padding(4)
            };

            var pic = new PictureBox
            {
                Dock = DockStyle.Top,
                Height = 154,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = RenkGirdi,
                Cursor = Cursors.Hand,
                Image = VizyonKatalogApiServisi.SanatsalAfisCiz(etk, 144, 154)
            };

            var lblBaslik = new Label
            {
                Text = etk.Baslik,
                Dock = DockStyle.Top,
                Height = 26,
                ForeColor = RenkMetinBeyaz,
                Font = new Font("Segoe UI Semibold", 8.5F),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = true,
                Cursor = Cursors.Hand
            };

            var lblAlt = new Label
            {
                Text = $"{(tiyatroMu ? "🎭" : "🎬")} ★ {etk.Puan:F1} • {etk.TabanFiyat:C0}",
                Dock = DockStyle.Fill,
                ForeColor = tiyatroMu ? Color.FromArgb(251, 113, 133) : RenkAltinAcik,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };

            void SecimYap(object? s, EventArgs e) => EtkinligiFormaYukle(etk);
            kart.Click += SecimYap;
            pic.Click += SecimYap;
            lblBaslik.Click += SecimYap;
            lblAlt.Click += SecimYap;

            kart.Controls.Add(lblAlt);
            kart.Controls.Add(lblBaslik);
            kart.Controls.Add(pic);

            _flpAfisVitrini.Controls.Add(kart);
            kartEslestirmeleri.Add((etk, pic));
        }

        _flpAfisVitrini.ResumeLayout();

        // Arka planda gerçek sinema posterlerini indirip kartları güncelle
        foreach (var (etk, pic) in kartEslestirmeleri)
        {
            if (pic.IsDisposed) continue;
            var afis = await _vizyonApi.EtkinlikAfisiGetirAsync(etk, 144, 154);
            if (!pic.IsDisposed)
                pic.Image = afis;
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

                // Orta koridor efekti için yan boşluk
                int solMargin = (c == (salon.SiraBasiKoltuk / 2) + 1) ? 14 : 4;

                var btnKoltuk = new Button
                {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(solMargin, 5, 4, 5),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 8.8F, FontStyle.Bold),
                    Tag = koltukKodu,
                    Cursor = doluMu ? Cursors.Hand : Cursors.Hand
                };
                btnKoltuk.FlatAppearance.BorderSize = 1;

                if (doluMu)
                {
                    btnKoltuk.Text = $"💺 {koltukKodu}\nDOLU";
                    btnKoltuk.BackColor = Color.FromArgb(159, 18, 57);
                    btnKoltuk.ForeColor = Color.FromArgb(254, 205, 211);
                    btnKoltuk.FlatAppearance.BorderColor = RenkKadifeKirmizi;
                    btnKoltuk.Click += (_, _) =>
                    {
                        MessageBox.Show(
                            $"Koltuk No  : {koltukKodu}\n" +
                            $"Bilet Kodu : {mevcutBilet!.BiletKodu}\n" +
                            $"İzleyici   : {mevcutBilet.Musteri?.AdSoyad}\n" +
                            $"Bilet Türü : {mevcutBilet.BiletTipi} ({mevcutBilet.OdenenTutar:C2})",
                            "Dolu Koltuk Detayı",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    };
                }
                else if (seciliMi)
                {
                    btnKoltuk.Text = $"⭐ {koltukKodu}\nSEÇİLİ";
                    btnKoltuk.BackColor = RenkAltin;
                    btnKoltuk.ForeColor = Color.FromArgb(15, 23, 42);
                    btnKoltuk.FlatAppearance.BorderColor = Color.White;
                }
                else
                {
                    // A sırası VIP koltuk rengi, diğerleri zümrüt yeşili
                    bool vipSiraMi = r == 0;
                    btnKoltuk.Text = vipSiraMi ? $"👑 {koltukKodu}\nVIP BOŞ" : $"💺 {koltukKodu}\nBOŞ";
                    btnKoltuk.BackColor = vipSiraMi ? Color.FromArgb(30, 64, 175) : Color.FromArgb(6, 95, 70);
                    btnKoltuk.ForeColor = Color.White;
                    btnKoltuk.FlatAppearance.BorderColor = vipSiraMi ? Color.FromArgb(96, 165, 250) : RenkZumrutYesil;
                    btnKoltuk.Click += (s, _) =>
                    {
                        _secilenKoltukKodu = (string)((Button)s!).Tag!;
                        if (vipSiraMi)
                            _cmbBiletTipi.SelectedItem = BiletTipi.VIP;
                        KoltukHaritasiniCiz();
                        _pnlGorselBiletFisi.Invalidate();
                    };
                }

                _pnlKoltukHaritasi.Controls.Add(btnKoltuk, c - 1, r);
            }
        }

        _pnlKoltukHaritasi.ResumeLayout();
    }

    // =========================================================================
    // OLAY İŞLEYİCİLER (EVENT HANDLERS)
    // =========================================================================
    private void BtnBiletKes_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_cmbSatisSeans.SelectedItem is not SeansSecimElemani seansElemani)
                throw new InvalidOperationException("Lütfen bir seans seçin.");

            if (_cmbSatisMusteri.SelectedItem is not MusteriSecimElemani musteriElemani)
                throw new InvalidOperationException("Lütfen bir müşteri seçin.");

            if (string.IsNullOrWhiteSpace(_secilenKoltukKodu))
                throw new InvalidOperationException("Lütfen sahne haritasından boş bir koltuğa tıklayın.");

            var biletTipi = (BiletTipi)(_cmbBiletTipi.SelectedItem ?? BiletTipi.Tam);
            var seciliKampanya = (_cmbKampanya.SelectedItem as KampanyaSecimElemani)?.Strateji;

            var kesilenBilet = _servis.BiletSat(
                seansElemani.Seans.Id,
                musteriElemani.Musteri.Id,
                _secilenKoltukKodu,
                biletTipi,
                seciliKampanya);

            _secilenKoltukKodu = string.Empty;
            TumVerileriYenile();

            string indirimBilgisi = kesilenBilet.IndirimTutari > 0
                ? $"\nKampanya   : {kesilenBilet.UygulananKampanya} (-{kesilenBilet.IndirimTutari:C2})"
                : $"\nKampanya   : {kesilenBilet.UygulananKampanya}";

            MessageBox.Show(
                $"🎟️ Bilet başarıyla kesildi!\n\n" +
                $"Bilet Kodu : {kesilenBilet.BiletKodu}\n" +
                $"Etkinlik   : {seansElemani.Seans.Etkinlik?.Baslik}\n" +
                $"Koltuk No  : {kesilenBilet.KoltukNo}\n" +
                $"Bilet Türü : {kesilenBilet.BiletTipi}" +
                $"{indirimBilgisi}\n" +
                $"Ödenen     : {kesilenBilet.OdenenTutar:C2}",
                "Gişe Satışı Tamamlandı",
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
                $"{biletKodu} kodlu bileti iptal etmek ve koltuğu tekrar satışa açmak istediğinize emin misiniz?",
                "Bilet İptal Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (onay == DialogResult.Yes)
            {
                _servis.BiletIptalEt(biletId);
                TumVerileriYenile();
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
        if (bulunan != null)
            EtkinligiFormaYukle(bulunan);
    }

    private async void EtkinligiFormaYukle(Etkinlik bulunan)
    {
        _seciliEtkinlikId = bulunan.Id;
        _seciliAfisUrl = bulunan.AfisUrl;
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

        _picSeciliEtkinlikAfis.Image = await _vizyonApi.EtkinlikAfisiGetirAsync(bulunan, 160, 220);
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
        etkinlik.AfisUrl = _seciliAfisUrl;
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
                throw new InvalidOperationException("Lütfen vitrinden veya tablodan güncellenecek eseri seçin.");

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

    private async void CmbInternetSonuclari_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_cmbInternetSonuclari.SelectedItem is not InternetFilmSecimElemani secim)
            return;

        var film = secim.Film;
        _seciliAfisUrl = film.AfisUrl;
        _cmbEtkinlikTuruSecim.SelectedIndex = 0;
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

        _picSeciliEtkinlikAfis.Image = await _vizyonApi.EtkinlikAfisiGetirAsync(film, 160, 220);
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
                    // Çakışma olursa atla
                }
            }

            TumVerileriYenile();
            MessageBox.Show(
                $"'{secim.Film.Baslik}' orijinal sinema afişiyle birlikte veritabanına kaydedildi ve otomatik seans açıldı!",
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
                    ? $"İnternet sinema kataloğundan {eklenenSayisi} yeni popüler vizyon filmi orijinal posterleriyle çekildi ve salonlara seansları açıldı!"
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
            MessageBox.Show($"İzleyici '{musteri.AdSoyad}' kaydedildi.", "Kayıt Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
    // SİNEMATİK KOYU TEMA YARDIMCI KONTROL ÜRETİCİLERİ
    // =========================================================================
    private static Panel KoyuKartOlustur(string? baslik = null)
    {
        var pnl = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = RenkKart,
            Padding = new Padding(10),
            Margin = new Padding(4)
        };

        if (!string.IsNullOrWhiteSpace(baslik))
        {
            var lbl = new Label
            {
                Text = baslik,
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = RenkAltinAcik,
                Font = new Font("Segoe UI", 8.8F, FontStyle.Bold)
            };
            pnl.Controls.Add(lbl);
        }

        return pnl;
    }

    private static DataGridView OlusturSinematikGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = RenkKart,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(30, 41, 59),
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        };

        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(15, 23, 42),
            ForeColor = RenkAltinAcik,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Padding = new Padding(4)
        };
        grid.ColumnHeadersHeight = 34;

        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = RenkKart,
            ForeColor = RenkMetinBeyaz,
            SelectionBackColor = Color.FromArgb(180, 83, 9),
            SelectionForeColor = Color.White,
            Padding = new Padding(3)
        };

        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(26, 35, 54),
            ForeColor = RenkMetinBeyaz,
            SelectionBackColor = Color.FromArgb(180, 83, 9),
            SelectionForeColor = Color.White
        };

        grid.RowTemplate.Height = 28;
        return grid;
    }

    private static ComboBox OlusturKoyuCombo() => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        BackColor = RenkGirdi,
        ForeColor = RenkMetinBeyaz,
        FlatStyle = FlatStyle.Flat
    };

    private static TextBox OlusturKoyuTextBox(string varsayilan = "") => new()
    {
        Text = varsayilan,
        BackColor = RenkGirdi,
        ForeColor = RenkMetinBeyaz,
        BorderStyle = BorderStyle.FixedSingle
    };

    private static NumericUpDown OlusturKoyuNumeric(decimal min, decimal max, decimal val, int dec = 0, decimal inc = 1) => new()
    {
        Minimum = min,
        Maximum = max,
        Value = val,
        DecimalPlaces = dec,
        Increment = inc,
        BackColor = RenkGirdi,
        ForeColor = RenkMetinBeyaz
    };

    private static Label Etiket(string metin, bool vurgu = false) => new()
    {
        Text = metin,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = vurgu ? RenkAltinAcik : RenkMetinGri,
        Font = new Font("Segoe UI", 9F, vurgu ? FontStyle.Bold : FontStyle.Regular)
    };

    private static Button ButonOlustur(string metin, Color arkaPlan, Color? yaziRengi = null)
    {
        var btn = new Button
        {
            Text = metin,
            Dock = DockStyle.Fill,
            BackColor = arkaPlan,
            ForeColor = yaziRengi ?? Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9F),
            Cursor = Cursors.Hand,
            Margin = new Padding(3)
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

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

    private sealed record KampanyaSecimElemani(IIndirimStratejisi Strateji)
    {
        public override string ToString() => Strateji.KampanyaAdi;
    }
}
