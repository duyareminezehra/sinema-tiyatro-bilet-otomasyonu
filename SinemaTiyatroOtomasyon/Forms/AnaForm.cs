using System.Drawing;
using System.Drawing.Drawing2D;
using DevExpress.Data;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraReports.UI;
using DevExpress.XtraTab;
using SinemaTiyatroOtomasyon.AI;
using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;
using SinemaTiyatroOtomasyon.Reports;
using SinemaTiyatroOtomasyon.Services;
using SinemaTiyatroOtomasyon.Strategies;

namespace SinemaTiyatroOtomasyon.Forms;

/// <summary>
/// CINE & STAGE PRO — Sade, Ferah ve Modern DevExpress 26.2 FluentDesignForm Ana Ekranı.
/// Doğal WXI Darkness yuvarlatılmış bileşen dili, hamburger AccordionControl menüsü,
/// 6 odaklı tam ekran sayfa, ChartControl dashboard, Netflix tarzı afiş galerisi ve
/// QR kodlu XtraReport bilet çıktısını bir araya getirir.
/// </summary>
public class AnaForm : FluentDesignForm
{
    // --- VURGU RENK PALETİ (DevExpress WXI Darkness ile uyumlu) ---
    private static readonly Color RenkAltin = Color.FromArgb(245, 158, 11);
    private static readonly Color RenkAltinAcik = Color.FromArgb(251, 191, 36);
    private static readonly Color RenkKadife = Color.FromArgb(225, 29, 72);
    private static readonly Color RenkZumrut = Color.FromArgb(16, 185, 129);
    private static readonly Color RenkMavi = Color.FromArgb(37, 99, 235);
    private static readonly Color RenkMor = Color.FromArgb(124, 58, 237);
    private static readonly Color RenkMetinGri = Color.FromArgb(156, 163, 175);

    private readonly BiletSatisServisi _servis = new();
    private readonly IYapayZekaAsistani _aiAsistan = new YapayZekaAsistanServisi();
    private readonly VizyonKatalogApiServisi _vizyonApi = new();
    private readonly IndirimYoneticisi _indirimYoneticisi = new();

    // FluentDesignForm Kabuk Bileşenleri
    private readonly FluentDesignFormControl _fluentHeader = new();
    private readonly FluentDesignFormContainer _fluentContainer = new();
    private readonly AccordionControl _accordionMenu = new();
    private readonly NavigationFrame _navFrame = new();
    private readonly LabelControl _lblSayfaBaslik = new();
    private readonly ComboBoxEdit _cmbTemaSecim = OlusturDxCombo();

    // Sayfa 0: Genel Bakış (Dashboard)
    private readonly LabelControl _lblKpiEtkinlik = new();
    private readonly LabelControl _lblKpiSeans = new();
    private readonly LabelControl _lblKpiBilet = new();
    private readonly LabelControl _lblKpiCiro = new();
    private readonly LabelControl _lblDashboardDurum = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly ChartControl _chartCiro = new() { Dock = DockStyle.Fill };
    private readonly ChartControl _chartTip = new() { Dock = DockStyle.Fill };
    private readonly FlowLayoutPanel _flpDoluluk = new() { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = false, Padding = new Padding(4) };

    // Sayfa 1: Bilet Satışı (Sadece Sahne + Canlı VIP Bilet Önizleme & Ödeme)
    private readonly ComboBoxEdit _cmbSatisSeans = OlusturDxCombo();
    private readonly LabelControl _lblSeansOzet = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly TableLayoutPanel _pnlKoltukHaritasi = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12) };
    private readonly Panel _pnlGorselBiletFisi = new() { Dock = DockStyle.Fill };
    private readonly ToggleSwitch _tsHizliMusteri = new() { IsOn = true };
    private readonly TextEdit _txtHizliMusteriAd = new();
    private readonly TextEdit _txtHizliMusteriTel = new();
    private readonly ComboBoxEdit _cmbSatisMusteri = OlusturDxCombo();
    private readonly ComboBoxEdit _cmbBiletTipi = OlusturDxCombo();
    private readonly ComboBoxEdit _cmbKampanya = OlusturDxCombo();
    private readonly LabelControl _lblKampanyaDurum = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private Image? _aktifSeansAfisGorseli;
    private string _secilenKoltukKodu = string.Empty;

    // Sayfa 2: Satılan Biletler & Raporlar (Tam Ekran GridControl)
    private readonly GridControl _gridBiletler;
    private readonly GridView _gvBiletler;

    // Sayfa 3: Vizyon & Sahne Afiş Galerisi (Tam Ekran Poster Kartları)
    private readonly FlowLayoutPanel _flpAfisGaleri = new() { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12) };
    private readonly LabelControl _lblSeciliEserBilgi = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private string _vitrinFiltre = "Tumu"; // Tumu | Sinema | Tiyatro
    private Etkinlik? _seciliVitrinEtkinligi;
    private readonly Dictionary<int, PanelControl> _vitrinKartlari = new();

    // Sayfa 4: Salon, Seans & İzleyici (XtraTabControl — 3 Geniş Sekme)
    private readonly TextEdit _txtSalonAdi = new();
    private readonly ComboBoxEdit _cmbSalonTipi = OlusturDxCombo();
    private readonly SpinEdit _numSira = OlusturDxSpin(2, 12, 5, 0);
    private readonly SpinEdit _numKoltuk = OlusturDxSpin(2, 15, 8, 0);
    private readonly GridControl _gridSalonlar;
    private readonly GridView _gvSalonlar;

    private readonly ComboBoxEdit _cmbSeansEtkinlik = OlusturDxCombo();
    private readonly ComboBoxEdit _cmbSeansSalon = OlusturDxCombo();
    private readonly DateEdit _dtpSeansTarihi = new() { DateTime = DateTime.Today };
    private readonly TextEdit _txtSeansSaati = new() { Text = "20:00" };
    private readonly GridControl _gridSeanslar;
    private readonly GridView _gvSeanslar;

    private readonly TextEdit _txtMusteriAd = new();
    private readonly TextEdit _txtMusteriTel = new();
    private readonly TextEdit _txtMusteriEPosta = new();
    private readonly CheckEdit _chkMusteriOgrenci = new() { Text = "Öğrenci İndirimi" };
    private readonly GridControl _gridMusteriler;
    private readonly GridView _gvMusteriler;

    // Sayfa 5: AI Kültür-Sanat Asistanı
    private readonly TextEdit _txtAiSoru = new();
    private readonly MemoEdit _rtbAiYanit = new();

    public AnaForm()
    {
        Text = "CINE & STAGE PRO — Sinema ve Tiyatro Bilet Otomasyonu";
        Size = new Size(1440, 880);
        MinimumSize = new Size(1180, 720);
        StartPosition = FormStartPosition.CenterScreen;
        EnableAcrylicAccent = true;

        (_gridBiletler, _gvBiletler) = OlusturDxGrid(arama: true, gruplama: true, altToplam: true);
        (_gridSalonlar, _gvSalonlar) = OlusturDxGrid(arama: true, gruplama: false, altToplam: false);
        (_gridSeanslar, _gvSeanslar) = OlusturDxGrid(arama: true, gruplama: false, altToplam: false);
        (_gridMusteriler, _gvMusteriler) = OlusturDxGrid(arama: true, gruplama: false, altToplam: false);

        _txtSalonAdi.Properties.NullValuePrompt = "Örn: Salon 3 - Dolby Atmos";
        _txtSalonAdi.Properties.NullValuePromptShowForEmptyValue = true;
        _txtMusteriAd.Properties.NullValuePrompt = "Ad Soyad";
        _txtMusteriAd.Properties.NullValuePromptShowForEmptyValue = true;
        _txtMusteriTel.Properties.NullValuePrompt = "05XX XXX XX XX";
        _txtMusteriTel.Properties.NullValuePromptShowForEmptyValue = true;
        _txtMusteriEPosta.Properties.NullValuePrompt = "ornek@mail.com";
        _txtMusteriEPosta.Properties.NullValuePromptShowForEmptyValue = true;
        _txtAiSoru.Properties.NullValuePrompt = "Ne izlemek istersiniz? (Örn: Öğrenci bütçesine uygun eğlenceli müzikal veya 3D bilim kurgu öner...)";
        _txtAiSoru.Properties.NullValuePromptShowForEmptyValue = true;

        _rtbAiYanit.Properties.ReadOnly = true;
        _rtbAiYanit.Properties.Appearance.Font = new Font("Consolas", 10.5F);
        _rtbAiYanit.Properties.ScrollBars = ScrollBars.Vertical;

        _pnlGorselBiletFisi.Paint += PnlGorselBiletFisi_Paint;

        FluentKabuguKur();
        TumVerileriYenile();

        // Uygulama açıldığında arka planda gerçek zamanlı Türkiye Top Filmler listesini otomatik senkronize et
        Shown += async (_, _) => await CanliVizyonSenkronizeEtAsync(sessiz: true);
    }

    // =========================================================================
    // DEVEXPRESS FLUENTDESIGNFORM KABUK YAPISI (Üst Bar + Sol Menü + İçerik)
    // =========================================================================
    private void FluentKabuguKur()
    {
        // 1. Üst Fluent Başlık Çubuğu
        _fluentHeader.Dock = DockStyle.Top;
        _fluentHeader.Height = 52;
        _fluentHeader.FluentDesignForm = this;
        _fluentHeader.Padding = new Padding(12, 8, 16, 8);

        _lblSayfaBaslik.Text = "🏠  Genel Bakış & Gişe Özeti";
        _lblSayfaBaslik.Dock = DockStyle.Left;
        _lblSayfaBaslik.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        _lblSayfaBaslik.Appearance.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
        _lblSayfaBaslik.Appearance.ForeColor = RenkAltinAcik;
        _lblSayfaBaslik.Padding = new Padding(10, 0, 0, 0);

        // Sağ Üst Tema Seçici (Minimal ve Şık)
        var pnlTema = new Panel { Dock = DockStyle.Right, Width = 230, Padding = new Padding(0, 4, 4, 4) };
        _cmbTemaSecim.Dock = DockStyle.Fill;
        _cmbTemaSecim.Properties.Items.AddRange(new object[]
        {
            "🌙 WXI Darkness (Koyu)",
            "🖤 Office 2019 Black",
            "🔥 The Bezier Fireball",
            "☀️ WXI Clearness (Aydınlık)",
            "🌤️ WXI Calmness (Yumuşak)"
        });
        _cmbTemaSecim.SelectedIndex = 0;
        _cmbTemaSecim.SelectedIndexChanged += (_, _) =>
        {
            switch (_cmbTemaSecim.SelectedIndex)
            {
                case 0: UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, "Darkness"); break;
                case 1: UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Office2019Black); break;
                case 2: UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Bezier, "Fireball"); break;
                case 3: UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, "Clearness"); break;
                case 4: UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, "Calmness"); break;
            }
            _pnlGorselBiletFisi.Invalidate();
        };
        pnlTema.Controls.Add(_cmbTemaSecim);

        // Sağ Üst Pencere Kontrol Butonları (Arka Plana Al / Tam Ekran / Çıkış)
        var pnlPencere = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 148,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 2)
        };

        var btnKapat = new SimpleButton { Text = "✕", Size = new Size(42, 32), ToolTip = "Uygulamadan Çık", Cursor = Cursors.Hand, Margin = new Padding(4, 0, 0, 0) };
        btnKapat.Appearance.BackColor = RenkKadife;
        btnKapat.Appearance.ForeColor = Color.White;
        btnKapat.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        btnKapat.Appearance.Options.UseBackColor = true;
        btnKapat.Appearance.Options.UseForeColor = true;
        btnKapat.Click += (_, _) =>
        {
            if (XtraMessageBox.Show("Uygulamadan çıkmak istediğinize emin misiniz?", "Çıkış Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                Application.Exit();
        };

        var btnTamEkran = new SimpleButton { Text = "□", Size = new Size(42, 32), ToolTip = "Tam Ekran / Normal Boyut", Cursor = Cursors.Hand, Margin = new Padding(4, 0, 0, 0) };
        btnTamEkran.Appearance.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        btnTamEkran.Click += (_, _) =>
        {
            WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
            btnTamEkran.Text = WindowState == FormWindowState.Maximized ? "❐" : "□";
        };

        var btnKucult = new SimpleButton { Text = "—", Size = new Size(42, 32), ToolTip = "Arka Plana Al (Simge Durumuna Küçült)", Cursor = Cursors.Hand, Margin = new Padding(4, 0, 0, 0) };
        btnKucult.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        btnKucult.Click += (_, _) => WindowState = FormWindowState.Minimized;

        pnlPencere.Controls.AddRange(new Control[] { btnKapat, btnTamEkran, btnKucult });

        _fluentHeader.Controls.Add(_lblSayfaBaslik);
        _fluentHeader.Controls.Add(pnlTema);
        _fluentHeader.Controls.Add(pnlPencere);

        // 2. Sol Fluent AccordionControl (Hamburger Destekli Modern Yan Menü)
        _accordionMenu.Dock = DockStyle.Left;
        _accordionMenu.Width = 238;
        _accordionMenu.ViewType = AccordionControlViewType.HamburgerMenu;
        _accordionMenu.OptionsHamburgerMenu.DisplayMode = AccordionControlDisplayMode.Inline;
        _accordionMenu.ScrollBarMode = ScrollBarMode.Auto;
        _accordionMenu.AllowItemSelection = true;
        _accordionMenu.Appearance.Group.Normal.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _accordionMenu.Appearance.Group.Normal.ForeColor = RenkAltinAcik;
        _accordionMenu.Appearance.Item.Normal.Font = new Font("Segoe UI Semibold", 10F);

        var grpGenel = new AccordionControlElement { Style = ElementStyle.Group, Text = "CINE & STAGE PRO", Expanded = true };
        var elDash = new AccordionControlElement { Style = ElementStyle.Item, Text = "🏠   Genel Bakış", Tag = (0, "🏠  Genel Bakış & Canlı Analitik") };
        var elSatis = new AccordionControlElement { Style = ElementStyle.Item, Text = "🎟️   Bilet Satışı", Tag = (1, "🎟️  Gişe & İnteraktif Koltuk Sahnesi") };
        var elBiletler = new AccordionControlElement { Style = ElementStyle.Item, Text = "🧾   Satılan Biletler", Tag = (2, "🧾  Satılan Biletler, QR Çıktı & Raporlar") };
        grpGenel.Elements.AddRange(new[] { elDash, elSatis, elBiletler });

        var grpKatalog = new AccordionControlElement { Style = ElementStyle.Group, Text = "ETKİNLİK VE YÖNETİM", Expanded = true };
        var elVitrin = new AccordionControlElement { Style = ElementStyle.Item, Text = "🎬   Vizyon & Afiş Vitrini", Tag = (3, "🎬  Sinema & Tiyatro Afiş Galerisi") };
        var elYonetim = new AccordionControlElement { Style = ElementStyle.Item, Text = "🏛️   Salon & Seanslar", Tag = (4, "🏛️  Salon, Seans ve İzleyici Yönetimi") };
        grpKatalog.Elements.AddRange(new[] { elVitrin, elYonetim });

        var grpAi = new AccordionControlElement { Style = ElementStyle.Group, Text = "YAPAY ZEKA", Expanded = true };
        var elAi = new AccordionControlElement { Style = ElementStyle.Item, Text = "🤖   AI Asistanı", Tag = (5, "🤖  Yapay Zeka Kültür-Sanat Danışmanı") };
        grpAi.Elements.Add(elAi);

        _accordionMenu.Elements.AddRange(new[] { grpGenel, grpKatalog, grpAi });
        _accordionMenu.SelectedElement = elDash;
        _accordionMenu.ElementClick += (_, e) =>
        {
            if (e.Element.Style == ElementStyle.Item && e.Element.Tag is ValueTuple<int, string> hedef)
            {
                _navFrame.SelectedPageIndex = hedef.Item1;
                _lblSayfaBaslik.Text = hedef.Item2;
                if (hedef.Item1 == 0)
                    DashboardGuncelle();
            }
        };

        // 3. İçerik Konteyneri ve DevExpress NavigationFrame (6 Temiz Sayfa)
        _fluentContainer.Dock = DockStyle.Fill;
        _fluentContainer.Padding = new Padding(16, 12, 16, 16);

        _navFrame.Dock = DockStyle.Fill;
        _navFrame.AllowTransitionAnimation = DefaultBoolean.True;

        SayfaEkle("Dashboard", DashboardSayfasiniOlustur());
        SayfaEkle("BiletSatis", BiletSatisSayfasiniOlustur());
        SayfaEkle("SatilanBiletler", SatilanBiletlerSayfasiniOlustur());
        SayfaEkle("Vitrin", VitrinSayfasiniOlustur());
        SayfaEkle("Yonetim", YonetimSayfasiniOlustur());
        SayfaEkle("YapayZeka", YapayZekaSayfasiniOlustur());

        _navFrame.SelectedPageIndex = 0;
        _fluentContainer.Controls.Add(_navFrame);

        FluentDesignFormControl = _fluentHeader;
        NavigationControl = _accordionMenu;

        Controls.Add(_fluentContainer);
        Controls.Add(_accordionMenu);
        Controls.Add(_fluentHeader);
    }

    private void SayfaEkle(string ad, Control icerik)
    {
        var page = new NavigationPage { Name = ad };
        icerik.Dock = DockStyle.Fill;
        page.Controls.Add(icerik);
        _navFrame.Pages.Add(page);
    }

    // =========================================================================
    // SAYFA 0: GENEL BAKIŞ (MODERN FERAH DASHBOARD + DEVEXPRESS CHARTS)
    // =========================================================================
    private Control DashboardSayfasiniOlustur()
    {
        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 4,
            ColumnCount = 1
        };
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 134));

        // 0. Canlı Senkronizasyon Bilgi Şeridi + Hızlı Güncelle
        var ustDurum = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 6, 8), Padding = new Padding(12, 4, 8, 4) };
        var durumBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        durumBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        durumBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 195));

        _lblDashboardDurum.Text = "⏳ Güncel Türkiye sinema vizyonu ve 2026-2027 tiyatro repertuvarı senkronize ediliyor...";
        _lblDashboardDurum.Appearance.ForeColor = Color.FromArgb(52, 211, 153);
        _lblDashboardDurum.Appearance.Font = new Font("Segoe UI Semibold", 9F);
        _lblDashboardDurum.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        var btnDashYenile = OlusturDxButon("🔄 Canlı Vizyonu Yenile", RenkZumrut);
        btnDashYenile.Click += async (_, _) => await CanliVizyonSenkronizeEtAsync(sessiz: false);

        durumBar.Controls.Add(_lblDashboardDurum, 0, 0);
        durumBar.Controls.Add(btnDashYenile, 1, 0);
        ustDurum.Controls.Add(durumBar);
        ana.Controls.Add(ustDurum, 0, 0);

        // 1. Üst 4 Ferah KPI Kartı
        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
        for (int i = 0; i < 4; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        kpiRow.Controls.Add(KpiKartiOlustur("🎬 VİZYON & 🎭 SAHNE", _lblKpiEtkinlik, RenkAltin), 0, 0);
        kpiRow.Controls.Add(KpiKartiOlustur("📅 AKTİF SEANS", _lblKpiSeans, Color.FromArgb(56, 189, 248)), 1, 0);
        kpiRow.Controls.Add(KpiKartiOlustur("🎟️ SATILAN BİLET", _lblKpiBilet, RenkZumrut), 2, 0);
        kpiRow.Controls.Add(KpiKartiOlustur("💎 TOPLAM CİRO", _lblKpiCiro, RenkKadife), 3, 0);
        ana.Controls.Add(kpiRow, 0, 1);

        // 2. Orta 2 DevExpress ChartControl (Geniş ve Nefes Alan)
        var grafikler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
        grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        var kartCiro = KartOlustur("Gişe Performansı & Güncel Vizyon Fiyatları");
        kartCiro.Margin = new Padding(0, 0, 8, 0);
        kartCiro.Controls.Add(_chartCiro);
        _chartCiro.BringToFront();

        var kartTip = KartOlustur("Satış & Katalog Dağılımı (Sinema / Tiyatro)");
        kartTip.Margin = new Padding(8, 0, 0, 0);
        kartTip.Controls.Add(_chartTip);
        _chartTip.BringToFront();

        grafikler.Controls.Add(kartCiro, 0, 0);
        grafikler.Controls.Add(kartTip, 1, 0);
        ana.Controls.Add(grafikler, 0, 2);

        // 3. Alt Yatay Salon Doluluk Şeridi (ProgressBarControl — Tıklayınca Bilet Satışına Gider)
        var kartDoluluk = KartOlustur("Canlı Seans Salon Doluluk Oranları (Hızlı Bilet Satışı İçin Karta Tıklayın)");
        kartDoluluk.Controls.Add(_flpDoluluk);
        _flpDoluluk.BringToFront();
        ana.Controls.Add(kartDoluluk, 0, 3);

        return ana;
    }

    private static PanelControl KpiKartiOlustur(string baslik, LabelControl degerLbl, Color vurgu)
    {
        var kart = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(6, 2, 6, 2),
            Padding = new Padding(18, 12, 16, 10)
        };
        kart.Paint += (_, e) =>
        {
            using var firca = new SolidBrush(vurgu);
            e.Graphics.FillRectangle(firca, 0, 8, 4, kart.Height - 16);
        };

        var lbl = new LabelControl
        {
            Text = baslik,
            Dock = DockStyle.Top,
            Height = 22,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        lbl.Appearance.ForeColor = RenkMetinGri;
        lbl.Appearance.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);

        degerLbl.Text = "0";
        degerLbl.Dock = DockStyle.Fill;
        degerLbl.AutoSizeMode = LabelAutoSizeMode.None;
        degerLbl.Appearance.Font = new Font("Segoe UI", 19F, FontStyle.Bold);
        degerLbl.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        kart.Controls.Add(degerLbl);
        kart.Controls.Add(lbl);
        return kart;
    }

    // =========================================================================
    // SAYFA 1: BİLET SATIŞI (FERAH, SADE VE ODAKLI — SADECE SAHNE + ÖDEME)
    // =========================================================================
    private Control BiletSatisSayfasiniOlustur()
    {
        var bolme = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        bolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        bolme.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

        // SOL: Seans Seçimi + Parlak Perde + Geniş Koltuk Haritası
        var solKart = KartOlustur();
        solKart.Margin = new Padding(0, 0, 10, 0);

        var sol = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1 };
        sol.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        sol.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        sol.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        sol.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var seansSatir = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        seansSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        seansSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        seansSatir.Controls.Add(Etiket("Seans Seçin:", true), 0, 0);
        _cmbSatisSeans.Dock = DockStyle.Fill;
        _cmbSatisSeans.Properties.Appearance.Font = new Font("Segoe UI Semibold", 10F);
        seansSatir.Controls.Add(_cmbSatisSeans, 1, 0);
        sol.Controls.Add(seansSatir, 0, 0);

        _lblSeansOzet.Appearance.ForeColor = RenkMetinGri;
        _lblSeansOzet.Appearance.Font = new Font("Segoe UI", 8.8F);
        _lblSeansOzet.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        sol.Controls.Add(_lblSeansOzet, 0, 1);

        var pnlPerde = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        pnlPerde.Paint += PnlPerde_Paint;
        sol.Controls.Add(pnlPerde, 0, 2);

        sol.Controls.Add(_pnlKoltukHaritasi, 0, 3);
        solKart.Controls.Add(sol);

        // SAĞ: Canlı Barkodlu VIP Bilet Fişi + Sade Ödeme Kartı
        var sag = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 240));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var fisKart = KartOlustur();
        fisKart.Margin = new Padding(6, 0, 0, 10);
        fisKart.Padding = new Padding(6);
        fisKart.Controls.Add(_pnlGorselBiletFisi);
        sag.Controls.Add(fisKart, 0, 0);

        var odemeKart = KartOlustur("Bilet, İzleyici & Kampanya");
        odemeKart.Margin = new Padding(6, 4, 0, 0);

        var odemeGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(4, 6, 4, 4) };
        odemeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        odemeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        odemeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        odemeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        odemeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        odemeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        odemeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        odemeGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        odemeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        _tsHizliMusteri.Dock = DockStyle.Fill;
        _tsHizliMusteri.Properties.OnText = "🆕 Hızlı / Yeni İzleyici";
        _tsHizliMusteri.Properties.OffText = "👤 Kayıtlı Üye Seç";
        _tsHizliMusteri.Properties.AutoWidth = true;

        _txtHizliMusteriAd.Properties.NullValuePrompt = "İzleyici Adı Soyadı";
        _txtHizliMusteriAd.Properties.NullValuePromptShowForEmptyValue = true;
        _txtHizliMusteriTel.Properties.NullValuePrompt = "Telefon (Opsiyonel)";
        _txtHizliMusteriTel.Properties.NullValuePromptShowForEmptyValue = true;

        var pnlHizliGirdi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        pnlHizliGirdi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        pnlHizliGirdi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        _txtHizliMusteriAd.Dock = DockStyle.Fill;
        _txtHizliMusteriAd.Margin = new Padding(0, 0, 6, 0);
        _txtHizliMusteriTel.Dock = DockStyle.Fill;
        pnlHizliGirdi.Controls.Add(_txtHizliMusteriAd, 0, 0);
        pnlHizliGirdi.Controls.Add(_txtHizliMusteriTel, 1, 0);

        var pnlIzleyiciKapsayici = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        _cmbSatisMusteri.Dock = DockStyle.Fill;
        _cmbSatisMusteri.Visible = false;
        pnlIzleyiciKapsayici.Controls.Add(pnlHizliGirdi);
        pnlIzleyiciKapsayici.Controls.Add(_cmbSatisMusteri);

        _tsHizliMusteri.Toggled += (_, _) =>
        {
            bool hizliMi = _tsHizliMusteri.IsOn;
            pnlHizliGirdi.Visible = hizliMi;
            _cmbSatisMusteri.Visible = !hizliMi;
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
        };

        _txtHizliMusteriAd.EditValueChanged += (_, _) =>
        {
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
        };

        _cmbBiletTipi.Properties.Items.AddRange(new object[] { BiletTipi.Tam, BiletTipi.Ogrenci, BiletTipi.VIP });
        _cmbBiletTipi.SelectedIndex = 0;

        _cmbKampanya.Properties.Items.Clear();
        foreach (var s in _indirimYoneticisi.TumStratejileriGetir())
            _cmbKampanya.Properties.Items.Add(new KampanyaSecimElemani(s));
        if (_cmbKampanya.Properties.Items.Count > 0)
            _cmbKampanya.SelectedIndex = 0;

        _cmbSatisSeans.SelectedIndexChanged += async (_, _) =>
        {
            _secilenKoltukKodu = string.Empty;
            KoltukHaritasiniCiz();
            KampanyaDurumunuGuncelle();
            await AktifSeansAfisiniYukleAsync();
            _pnlGorselBiletFisi.Invalidate();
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
            if (!_tsHizliMusteri.IsOn && _cmbSatisMusteri.SelectedItem is MusteriSecimElemani m)
                _cmbBiletTipi.SelectedItem = m.Musteri.OgrenciMi ? BiletTipi.Ogrenci : BiletTipi.Tam;
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
        };

        SatirEkle(odemeGrid, 0, "Satış Modu:", _tsHizliMusteri);
        SatirEkle(odemeGrid, 1, "İzleyici:", pnlIzleyiciKapsayici);
        SatirEkle(odemeGrid, 2, "Bilet Türü:", _cmbBiletTipi);
        SatirEkle(odemeGrid, 3, "Kampanya:", _cmbKampanya);

        _lblKampanyaDurum.Appearance.Font = new Font("Segoe UI", 8.8F, FontStyle.Italic);
        _lblKampanyaDurum.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        odemeGrid.Controls.Add(_lblKampanyaDurum, 0, 4);
        odemeGrid.SetColumnSpan(_lblKampanyaDurum, 2);

        // Hızlı ipucu etiketi
        var lblIpucu = new LabelControl
        {
            Text = "💡 Hızlı modda yeni izleyici otomatik kaydedilir ve bileti tek tıkla kesilir.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        lblIpucu.Appearance.ForeColor = RenkMetinGri;
        lblIpucu.Appearance.Font = new Font("Segoe UI", 8.5F);
        lblIpucu.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;
        odemeGrid.Controls.Add(lblIpucu, 0, 5);
        odemeGrid.SetColumnSpan(lblIpucu, 2);

        var btnKes = OlusturDxButon("🎟️  BİLETİ ONAYLA VE KES", RenkAltin, Color.FromArgb(15, 23, 42));
        btnKes.Appearance.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        btnKes.Click += BtnBiletKes_Click;
        odemeGrid.Controls.Add(btnKes, 0, 6);
        odemeGrid.SetColumnSpan(btnKes, 2);

        odemeKart.Controls.Add(odemeGrid);
        odemeGrid.BringToFront();
        sag.Controls.Add(odemeKart, 0, 1);

        bolme.Controls.Add(solKart, 0, 0);
        bolme.Controls.Add(sag, 1, 0);
        return bolme;
    }

    // =========================================================================
    // SAYFA 2: SATILAN BİLETLER & DEVEXPRESS RAPORLAMA (TAM EKRAN FERAH)
    // =========================================================================
    private Control SatilanBiletlerSayfasiniOlustur()
    {
        var ana = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var bar = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(10, 6, 10, 6) };
        var flp = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };

        var btnQr = OlusturDxButon("🖨️  VIP Bilet Önizle / Yazdır", RenkAltin, Color.FromArgb(15, 23, 42));
        btnQr.Size = new Size(235, 38);
        btnQr.Click += BtnQrBiletYazdir_Click;

        var btnExcel = OlusturDxButon("📊  Excel'e Aktar (.xlsx)", RenkZumrut);
        btnExcel.Size = new Size(185, 38);
        btnExcel.Click += BtnExcelRapor_Click;

        var btnPdf = OlusturDxButon("📄  Tabloyu PDF İndir", RenkMavi);
        btnPdf.Size = new Size(175, 38);
        btnPdf.Click += BtnPdfRapor_Click;

        var btnIptal = OlusturDxButon("❌  Seçili Bileti İptal Et", RenkKadife);
        btnIptal.Size = new Size(175, 38);
        btnIptal.Click += BtnBiletIptal_Click;

        flp.Controls.AddRange(new Control[] { btnQr, btnExcel, btnPdf, btnIptal });
        bar.Controls.Add(flp);

        var gridKart = KartOlustur();
        gridKart.Controls.Add(_gridBiletler);

        ana.Controls.Add(bar, 0, 0);
        ana.Controls.Add(gridKart, 0, 1);
        return ana;
    }

    // =========================================================================
    // SAYFA 3: VİZYON & SAHNE AFİŞ GALERİSİ (NETFLIX TARZI + MODAL FORMLAR)
    // =========================================================================
    private Control VitrinSayfasiniOlustur()
    {
        var ana = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        // Üst Temiz Aksiyon ve Filtre Çubuğu
        var ustKart = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(10, 6, 10, 6) };
        var ust = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));

        var solFiltre = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        var btnTumu = OlusturDxButon("✨ Tümü", Color.FromArgb(51, 65, 85));
        btnTumu.Size = new Size(88, 36);
        btnTumu.Click += (_, _) => { _vitrinFiltre = "Tumu"; _ = AfisGalerisiniCizAsync(_servis.TumEtkinlikleriGetir()); };

        var btnSinema = OlusturDxButon("🎬 Sinema", Color.FromArgb(30, 58, 138));
        btnSinema.Size = new Size(98, 36);
        btnSinema.Click += (_, _) => { _vitrinFiltre = "Sinema"; _ = AfisGalerisiniCizAsync(_servis.TumEtkinlikleriGetir()); };

        var btnTiyatro = OlusturDxButon("🎭 Tiyatro", Color.FromArgb(136, 19, 55));
        btnTiyatro.Size = new Size(98, 36);
        btnTiyatro.Click += (_, _) => { _vitrinFiltre = "Tiyatro"; _ = AfisGalerisiniCizAsync(_servis.TumEtkinlikleriGetir()); };

        solFiltre.Controls.AddRange(new Control[] { btnTumu, btnSinema, btnTiyatro });

        var sagAksiyon = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };

        var btnSil = OlusturDxButon("🗑️ Sil", RenkKadife);
        btnSil.Size = new Size(80, 36);
        btnSil.Click += BtnVitrinSil_Click;

        var btnDuzenle = OlusturDxButon("✏️ Düzenle", RenkMavi);
        btnDuzenle.Size = new Size(102, 36);
        btnDuzenle.Click += BtnVitrinDuzenle_Click;

        var btnInternet = OlusturDxButon("🔎 Film Ara", RenkMor);
        btnInternet.Size = new Size(112, 36);
        btnInternet.Click += BtnInternetPenceresiAc_Click;

        var btnCanliYenile = OlusturDxButon("🔄 Güncel Vizyonu Çek", RenkZumrut);
        btnCanliYenile.Size = new Size(178, 36);
        btnCanliYenile.Click += async (_, _) => await CanliVizyonSenkronizeEtAsync(sessiz: false);

        var btnYeni = OlusturDxButon("➕ Yeni Eser", RenkAltin, Color.FromArgb(15, 23, 42));
        btnYeni.Size = new Size(115, 36);
        btnYeni.Click += BtnYeniEserAc_Click;

        sagAksiyon.Controls.AddRange(new Control[] { btnSil, btnDuzenle, btnInternet, btnCanliYenile, btnYeni });

        ust.Controls.Add(solFiltre, 0, 0);
        ust.Controls.Add(sagAksiyon, 1, 0);
        ustKart.Controls.Add(ust);

        // Orta Tam Ekran Poster Galerisi
        var galeriKart = KartOlustur();
        galeriKart.Controls.Add(_flpAfisGaleri);

        // Alt Seçili Eser Özet Çubuğu
        var altKart = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 0), Padding = new Padding(12, 4, 12, 4) };
        _lblSeciliEserBilgi.Text = "💡 Düzenlemek veya silmek istediğiniz film/tiyatro afişine tıklayın (Çift tıklama doğrudan düzenleme penceresini açar).";
        _lblSeciliEserBilgi.Appearance.ForeColor = RenkAltinAcik;
        _lblSeciliEserBilgi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        altKart.Controls.Add(_lblSeciliEserBilgi);

        ana.Controls.Add(ustKart, 0, 0);
        ana.Controls.Add(galeriKart, 0, 1);
        ana.Controls.Add(altKart, 0, 2);
        return ana;
    }

    // =========================================================================
    // SAYFA 4: SALON, SEANS & İZLEYİCİ (DEVEXPRESS XTRATABCONTROL — 3 GENİŞ SEKME)
    // =========================================================================
    private Control YonetimSayfasiniOlustur()
    {
        var tabControl = new XtraTabControl { Dock = DockStyle.Fill };
        tabControl.AppearancePage.Header.Font = new Font("Segoe UI Semibold", 10F);

        // SEKME 1: SALONLAR
        var tabSalon = new XtraTabPage { Text = "🏛️  Salonlar & Sahneler", Padding = new Padding(12) };
        var pnlSalon = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        pnlSalon.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        pnlSalon.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var barSalon = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12, 10, 12, 10) };
        var sGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 8, RowCount = 1 };
        sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 75));
        sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 55));
        sGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

        _cmbSalonTipi.Properties.Items.AddRange(new object[] { "Sinema Salonu", "IMAX Sinema", "Tiyatro Sahnesi", "Oda Tiyatrosu" });
        _cmbSalonTipi.SelectedIndex = 0;

        var pnlKoltukBtn = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        pnlKoltukBtn.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 75));
        pnlKoltukBtn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _numKoltuk.Dock = DockStyle.Fill;
        var btnSalonEkle = OlusturDxButon("➕ Salon Ekle", RenkZumrut);
        btnSalonEkle.Click += BtnSalonEkle_Click;
        pnlKoltukBtn.Controls.Add(_numKoltuk, 0, 0);
        pnlKoltukBtn.Controls.Add(btnSalonEkle, 1, 0);

        _txtSalonAdi.Dock = DockStyle.Fill;
        _cmbSalonTipi.Dock = DockStyle.Fill;
        _numSira.Dock = DockStyle.Fill;

        sGrid.Controls.Add(Etiket("Salon Adı:"), 0, 0);
        sGrid.Controls.Add(_txtSalonAdi, 1, 0);
        sGrid.Controls.Add(Etiket("Tip:"), 2, 0);
        sGrid.Controls.Add(_cmbSalonTipi, 3, 0);
        sGrid.Controls.Add(Etiket("Sıra:"), 4, 0);
        sGrid.Controls.Add(_numSira, 5, 0);
        sGrid.Controls.Add(Etiket("Koltuk:"), 6, 0);
        sGrid.Controls.Add(pnlKoltukBtn, 7, 0);
        barSalon.Controls.Add(sGrid);

        pnlSalon.Controls.Add(barSalon, 0, 0);
        pnlSalon.Controls.Add(_gridSalonlar, 0, 1);
        tabSalon.Controls.Add(pnlSalon);

        // SEKME 2: SEANS PLANLAMA
        var tabSeans = new XtraTabPage { Text = "📅  Seans Planlama", Padding = new Padding(12) };
        var pnlSeans = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        pnlSeans.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        pnlSeans.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var barSeans = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12, 10, 12, 10) };
        var seGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 1 };
        seGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        seGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        seGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        seGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        seGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
        seGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        seGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 10));

        _cmbSeansEtkinlik.Dock = DockStyle.Fill;
        _cmbSeansSalon.Dock = DockStyle.Fill;
        _dtpSeansTarihi.Dock = DockStyle.Fill;
        _txtSeansSaati.Dock = DockStyle.Fill;

        var btnSeansEkle = OlusturDxButon("➕ Seans Aç", RenkMavi);
        btnSeansEkle.Click += BtnSeansEkle_Click;
        var btnSeansSil = OlusturDxButon("🗑️ Sil", RenkKadife);
        btnSeansSil.Click += BtnSeansSil_Click;

        seGrid.Controls.Add(_cmbSeansEtkinlik, 0, 0);
        seGrid.Controls.Add(_cmbSeansSalon, 1, 0);
        seGrid.Controls.Add(_dtpSeansTarihi, 2, 0);
        seGrid.Controls.Add(_txtSeansSaati, 3, 0);
        seGrid.Controls.Add(btnSeansEkle, 4, 0);
        seGrid.Controls.Add(btnSeansSil, 5, 0);
        barSeans.Controls.Add(seGrid);

        pnlSeans.Controls.Add(barSeans, 0, 0);
        pnlSeans.Controls.Add(_gridSeanslar, 0, 1);
        tabSeans.Controls.Add(pnlSeans);

        // SEKME 3: İZLEYİCİLER
        var tabMusteri = new XtraTabPage { Text = "👥  İzleyiciler & Müşteriler", Padding = new Padding(12) };
        var pnlMusteri = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        pnlMusteri.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        pnlMusteri.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var barMusteri = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12, 10, 12, 10) };
        var mGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1 };
        mGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
        mGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        mGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24));
        mGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        mGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));

        _txtMusteriAd.Dock = DockStyle.Fill;
        _txtMusteriTel.Dock = DockStyle.Fill;
        _txtMusteriEPosta.Dock = DockStyle.Fill;
        _chkMusteriOgrenci.Dock = DockStyle.Fill;

        var btnMusteriEkle = OlusturDxButon("➕ İzleyici Kaydet", RenkAltin, Color.FromArgb(15, 23, 42));
        btnMusteriEkle.Click += BtnMusteriEkle_Click;

        mGrid.Controls.Add(_txtMusteriAd, 0, 0);
        mGrid.Controls.Add(_txtMusteriTel, 1, 0);
        mGrid.Controls.Add(_txtMusteriEPosta, 2, 0);
        mGrid.Controls.Add(_chkMusteriOgrenci, 3, 0);
        mGrid.Controls.Add(btnMusteriEkle, 4, 0);
        barMusteri.Controls.Add(mGrid);

        pnlMusteri.Controls.Add(barMusteri, 0, 0);
        pnlMusteri.Controls.Add(_gridMusteriler, 0, 1);
        tabMusteri.Controls.Add(pnlMusteri);

        tabControl.TabPages.AddRange(new[] { tabSalon, tabSeans, tabMusteri });
        return tabControl;
    }

    // =========================================================================
    // SAYFA 5: YAPAY ZEKA KÜLTÜR-SANAT ASİSTANI
    // =========================================================================
    private Control YapayZekaSayfasiniOlustur()
    {
        var pnl = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        pnl.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        pnl.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        pnl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var soruKart = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        var soruBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        soruBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        soruBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));

        _txtAiSoru.Dock = DockStyle.Fill;
        _txtAiSoru.Properties.Appearance.Font = new Font("Segoe UI", 11F);
        var btnSor = OlusturDxButon("✨ Yapay Zekaya Sor", RenkAltin, Color.FromArgb(15, 23, 42));
        btnSor.Click += async (_, _) => await AiOneriCalistirAsync(_txtAiSoru.Text);

        soruBar.Controls.Add(_txtAiSoru, 0, 0);
        soruBar.Controls.Add(btnSor, 1, 0);
        soruKart.Controls.Add(soruBar);

        var chipBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        chipBar.Controls.Add(HazirChipOlustur("🎭 Öğrenci bütçeli müzikal / tiyatro", "Öğrenci bütçesine uygun eğlenceli bir müzikal veya komedi tiyatro oyunu öner"));
        chipBar.Controls.Add(HazirChipOlustur("🎬 3D IMAX bilim kurgu sinema", "Görsel efektleri güçlü 3D bilim kurgu ve macera sinema filmi öner"));
        chipBar.Controls.Add(HazirChipOlustur("👨‍👩‍👧 Aile ve çocuklara uygun", "Hafta sonu ailece izlenebilecek kısa ve neşeli animasyon veya oyun öner"));

        var btnGise = OlusturDxButon("📊 AI Gişe Doluluk Raporu", RenkZumrut);
        btnGise.Size = new Size(210, 36);
        btnGise.Click += BtnGiseAnaliz_Click;
        chipBar.Controls.Add(btnGise);

        var yanitKart = KartOlustur("Yapay Zeka Öneri & Analiz Çıktısı (Gemini Bulut API + Yerel Akıllı Motor)");
        _rtbAiYanit.Dock = DockStyle.Fill;
        yanitKart.Controls.Add(_rtbAiYanit);
        _rtbAiYanit.BringToFront();

        pnl.Controls.Add(soruKart, 0, 0);
        pnl.Controls.Add(chipBar, 0, 1);
        pnl.Controls.Add(yanitKart, 0, 2);
        return pnl;
    }

    private SimpleButton HazirChipOlustur(string baslik, string sorgu)
    {
        var btn = new SimpleButton { Text = baslik, Size = new Size(240, 36), Margin = new Padding(0, 2, 8, 2) };
        btn.Click += async (_, _) =>
        {
            _txtAiSoru.Text = sorgu;
            await AiOneriCalistirAsync(sorgu);
        };
        return btn;
    }

    // =========================================================================
    // ÇİZİMLER: PARLAK PERDE VE CANLI BARKODLU VIP BİLET FİŞİ
    // =========================================================================
    private static void PnlPerde_Paint(object? sender, PaintEventArgs e)
    {
        if (sender is not Panel p) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = p.Width, h = p.Height;

        using (var isik = new LinearGradientBrush(
            new Rectangle(50, 6, Math.Max(20, w - 100), h),
            Color.FromArgb(45, 245, 158, 11),
            Color.FromArgb(0, 20, 20, 20),
            LinearGradientMode.Vertical))
        {
            g.FillPolygon(isik, new[] { new Point(70, 12), new Point(w - 70, 12), new Point(w - 20, h), new Point(20, h) });
        }

        using (var golge = new Pen(Color.FromArgb(80, 245, 158, 11), 6))
        using (var yay = new Pen(RenkAltinAcik, 2.5F))
        {
            var r = new Rectangle(60, 8, Math.Max(20, w - 120), 32);
            g.DrawArc(golge, r, 180, 180);
            g.DrawArc(yay, r, 180, 180);
        }

        using var font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        using var firca = new SolidBrush(RenkMetinGri);
        var sf = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString("S A H N E   /   P E R D E     •     Mavi: VIP   |   Yeşil: Boş   |   Altın: Seçili   |   Kırmızı: Dolu",
            font, firca, new RectangleF(0, 28, w, 22), sf);
    }

    private void PnlGorselBiletFisi_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        int w = _pnlGorselBiletFisi.Width;
        int h = _pnlGorselBiletFisi.Height;
        if (w < 160 || h < 100) return;

        var seans = (_cmbSatisSeans.SelectedItem as SeansSecimElemani)?.Seans;
        var musteri = AktifOnizlemeMusterisiGetir();
        var biletTipi = (BiletTipi)(_cmbBiletTipi.SelectedItem ?? BiletTipi.Tam);
        var indirimSonucu = AktifIndirimSonucunuHesapla(seans, musteri, biletTipi);
        decimal tutar = indirimSonucu?.SonTutar ?? 0m;
        bool tiyatroMu = seans?.Etkinlik is TiyatroOyunu;

        var rect = new Rectangle(4, 4, w - 8, h - 8);
        using (var bg = new LinearGradientBrush(rect, Color.FromArgb(30, 38, 54), Color.FromArgb(18, 22, 32), LinearGradientMode.Horizontal))
            g.FillRectangle(bg, rect);

        Color seritRenk = tiyatroMu ? RenkKadife : RenkAltin;
        using (var serit = new SolidBrush(seritRenk))
            g.FillRectangle(serit, 4, 4, w - 8, 30);

        using (var ustFont = new Font("Segoe UI", 9F, FontStyle.Bold))
        using (var ustBrush = new SolidBrush(tiyatroMu ? Color.White : Color.FromArgb(15, 23, 42)))
        {
            g.DrawString(tiyatroMu ? "🎭 VIP TİYATRO BİLETİ" : "🎬 VIP SİNEMA BİLETİ", ustFont, ustBrush, 14, 10);
        }

        using (var border = new Pen(Color.FromArgb(120, seritRenk), 1.5F))
            g.DrawRectangle(border, rect);

        // Sol minik poster önizlemesi
        int bilgiX = 14;
        if (_aktifSeansAfisGorseli != null && w > 420)
        {
            g.DrawImage(_aktifSeansAfisGorseli, 14, 44, 72, 106);
            bilgiX = 96;
        }

        int kocanX = w - 138;
        using (var dash = new Pen(Color.FromArgb(100, 148, 163, 184), 1.5F) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            g.DrawLine(dash, kocanX, 34, kocanX, h - 6);

        using var eserFont = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        using var etiketFont = new Font("Segoe UI", 7.8F);
        using var degerFont = new Font("Segoe UI", 8.8F, FontStyle.Bold);
        using var beyaz = new SolidBrush(Color.White);
        using var gri = new SolidBrush(RenkMetinGri);
        using var altin = new SolidBrush(RenkAltinAcik);

        int metinGenislik = Math.Max(80, kocanX - bilgiX - 8);
        g.DrawString(seans?.Etkinlik?.Baslik ?? "Seans Seçin", eserFont, beyaz, new RectangleF(bilgiX, 42, metinGenislik, 26));
        g.DrawString($"{seans?.Salon?.SalonAdi ?? "-"}", degerFont, gri, new RectangleF(bilgiX, 70, metinGenislik, 20));
        g.DrawString(seans != null ? $"📅 {seans.SeansTarihi:dd.MM.yyyy}  •  {seans.SeansSaati}" : "-", degerFont, altin, new RectangleF(bilgiX, 92, metinGenislik, 20));
        string izleyiciGosterim = _tsHizliMusteri.IsOn
            ? (string.IsNullOrWhiteSpace(_txtHizliMusteriAd.Text) ? "Yeni İzleyici" : _txtHizliMusteriAd.Text.Trim())
            : (musteri?.AdSoyad ?? "-");
        g.DrawString($"👤 {izleyiciGosterim}  ({biletTipi})", etiketFont, beyaz, new RectangleF(bilgiX, 118, metinGenislik, 18));

        if (indirimSonucu != null)
        {
            using var kampBrush = new SolidBrush(indirimSonucu.KampanyaUygulandiMi ? Color.FromArgb(52, 211, 153) : RenkMetinGri);
            string kMetin = indirimSonucu.KampanyaUygulandiMi
                ? $"🏷️ {indirimSonucu.UygulananKampanya} (-{indirimSonucu.IndirimTutari:C2})"
                : "🏷️ Standart Tarife";
            g.DrawString(kMetin, degerFont, kampBrush, new RectangleF(14, h - 32, kocanX - 20, 20));
        }

        // Sağ Koçan: Koltuk + Fiyat + Barkod
        string koltuk = string.IsNullOrWhiteSpace(_secilenKoltukKodu) ? "SEÇİN" : _secilenKoltukKodu;
        var kRect = new Rectangle(kocanX + 12, 44, 112, 46);
        using (var kBrush = new SolidBrush(string.IsNullOrWhiteSpace(_secilenKoltukKodu) ? Color.FromArgb(51, 65, 85) : RenkZumrut))
            g.FillRectangle(kBrush, kRect);

        var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var kBaslikF = new Font("Segoe UI", 7F, FontStyle.Bold);
        using var kNoF = new Font("Segoe UI", 14F, FontStyle.Bold);
        g.DrawString("KOLTUK", kBaslikF, beyaz, new RectangleF(kocanX + 12, 46, 112, 14), sfC);
        g.DrawString(koltuk, kNoF, beyaz, new RectangleF(kocanX + 12, 58, 112, 30), sfC);

        if (indirimSonucu != null && indirimSonucu.KampanyaUygulandiMi)
        {
            using var cizili = new Font("Segoe UI", 8.5F, FontStyle.Strikeout);
            using var fiyatF = new Font("Segoe UI", 12.5F, FontStyle.Bold);
            g.DrawString($"{indirimSonucu.BazFiyat:C2}", cizili, gri, new RectangleF(kocanX + 8, 96, 120, 16), sfC);
            g.DrawString($"{tutar:C2}", fiyatF, altin, new RectangleF(kocanX + 8, 112, 120, 24), sfC);
        }
        else
        {
            using var fiyatF = new Font("Segoe UI", 13F, FontStyle.Bold);
            g.DrawString($"{tutar:C2}", fiyatF, altin, new RectangleF(kocanX + 8, 102, 120, 28), sfC);
        }

        int cx = kocanX + 14;
        int[] bars = { 3, 1, 2, 1, 3, 2, 1, 2, 3, 1, 2, 3, 1, 2, 1, 3, 2 };
        foreach (int b in bars)
        {
            g.FillRectangle(beyaz, cx, 144, b, 30);
            cx += b + 3;
        }
        using var kodF = new Font("Consolas", 7.2F);
        g.DrawString("CINE-STAGE-2026", kodF, gri, new RectangleF(kocanX + 8, 178, 120, 16), sfC);
    }

    // =========================================================================
    // VERİ YÜKLEME, DASHBOARD, AFİŞ GALERİSİ VE KOLTUK MATRİSİ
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

            // Seans Combo
            int? oncekiSeansId = (_cmbSatisSeans.SelectedItem as SeansSecimElemani)?.Seans.Id;
            _cmbSatisSeans.Properties.Items.Clear();
            foreach (var s in seanslar) _cmbSatisSeans.Properties.Items.Add(new SeansSecimElemani(s));
            if (_cmbSatisSeans.Properties.Items.Count > 0)
            {
                int idx = 0;
                if (oncekiSeansId.HasValue)
                    for (int i = 0; i < _cmbSatisSeans.Properties.Items.Count; i++)
                        if (((SeansSecimElemani)_cmbSatisSeans.Properties.Items[i]).Seans.Id == oncekiSeansId.Value) { idx = i; break; }
                _cmbSatisSeans.SelectedIndex = idx;
            }

            _cmbSatisMusteri.Properties.Items.Clear();
            foreach (var m in musteriler) _cmbSatisMusteri.Properties.Items.Add(new MusteriSecimElemani(m));
            if (_cmbSatisMusteri.Properties.Items.Count > 0) _cmbSatisMusteri.SelectedIndex = 0;

            // Biletler GridControl
            _gridBiletler.DataSource = biletler.Select(b => new
            {
                b.Id,
                Kod = b.BiletKodu,
                Etkinlik = b.Seans?.Etkinlik?.Baslik ?? "-",
                Kategori = b.Seans?.Etkinlik?.EtkinlikKategoriAdi ?? "-",
                Salon = b.Seans?.Salon?.SalonAdi ?? "-",
                Seans = $"{b.Seans?.SeansTarihi:dd.MM.yyyy} {b.Seans?.SeansSaati}",
                Koltuk = b.KoltukNo,
                Musteri = b.Musteri?.AdSoyad ?? "-",
                Tip = b.BiletTipi.ToString(),
                Kampanya = b.UygulananKampanya,
                Tutar = b.OdenenTutar,
                Durum = b.IptalEdildiMi ? "İPTAL" : "AKTİF"
            }).ToList();

            _gvBiletler.PopulateColumns();
            if (_gvBiletler.Columns["Id"] != null) _gvBiletler.Columns["Id"].Visible = false;
            if (_gvBiletler.Columns["Tutar"] != null)
            {
                _gvBiletler.Columns["Tutar"].DisplayFormat.FormatType = FormatType.Numeric;
                _gvBiletler.Columns["Tutar"].DisplayFormat.FormatString = "c2";
                _gvBiletler.Columns["Tutar"].Summary.Clear();
                _gvBiletler.Columns["Tutar"].Summary.Add(SummaryItemType.Sum, "Tutar", "Toplam: {0:c2}");
            }
            if (_gvBiletler.Columns["Kod"] != null)
            {
                _gvBiletler.Columns["Kod"].Summary.Clear();
                _gvBiletler.Columns["Kod"].Summary.Add(SummaryItemType.Count, "Kod", "{0} Bilet");
            }
            _gvBiletler.BestFitColumns();

            // Salon, Seans, Müşteri GridControl
            _gridSalonlar.DataSource = salonlar.Select(s => new { s.Id, Salon = s.SalonAdi, Tip = s.SalonTipi, Duzen = $"{s.SiraSayisi} Sıra x {s.SiraBasiKoltuk} Koltuk", Kapasite = s.ToplamKapasite }).ToList();
            _gvSalonlar.PopulateColumns();
            if (_gvSalonlar.Columns["Id"] != null) _gvSalonlar.Columns["Id"].Visible = false;

            _gridSeanslar.DataSource = seanslar.Select(s => new { s.Id, Etkinlik = s.Etkinlik?.Baslik ?? "-", Kategori = s.Etkinlik?.EtkinlikKategoriAdi ?? "-", Salon = s.Salon?.SalonAdi ?? "-", Tarih = s.SeansTarihi.ToString("dd.MM.yyyy"), Saat = s.SeansSaati, Satilan = s.Biletler.Count(b => !b.IptalEdildiMi) }).ToList();
            _gvSeanslar.PopulateColumns();
            if (_gvSeanslar.Columns["Id"] != null) _gvSeanslar.Columns["Id"].Visible = false;

            _gridMusteriler.DataSource = musteriler.Select(m => new { m.Id, AdSoyad = m.AdSoyad, m.Telefon, EPosta = m.EPosta, Tip = m.OgrenciMi ? "Öğrenci" : "Tam", SadakatPuani = m.SadakatPuani }).ToList();
            _gvMusteriler.PopulateColumns();
            if (_gvMusteriler.Columns["Id"] != null) _gvMusteriler.Columns["Id"].Visible = false;

            _cmbSeansEtkinlik.Properties.Items.Clear();
            foreach (var e in etkinlikler) _cmbSeansEtkinlik.Properties.Items.Add(new EtkinlikSecimElemani(e));
            if (_cmbSeansEtkinlik.Properties.Items.Count > 0) _cmbSeansEtkinlik.SelectedIndex = 0;

            _cmbSeansSalon.Properties.Items.Clear();
            foreach (var s in salonlar) _cmbSeansSalon.Properties.Items.Add(new SalonSecimElemani(s));
            if (_cmbSeansSalon.Properties.Items.Count > 0) _cmbSeansSalon.SelectedIndex = 0;

            DashboardGuncelle();
            KoltukHaritasiniCiz();
            KampanyaDurumunuGuncelle();
            _pnlGorselBiletFisi.Invalidate();
            _ = AktifSeansAfisiniYukleAsync();
            _ = AfisGalerisiniCizAsync(etkinlikler);

            if (string.IsNullOrWhiteSpace(_rtbAiYanit.Text))
                _ = AiOneriCalistirAsync("Bana vizyondaki en yüksek puanlı sinema ve tiyatro eserlerini analiz et.");
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Veriler yüklenirken hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DashboardGuncelle()
    {
        var etkinlikler = _servis.TumEtkinlikleriGetir();
        var seanslar = _servis.TumSeanslariDetayliGetir();
        var aktifBiletler = _servis.TumBiletleriDetayliGetir().Where(b => !b.IptalEdildiMi).ToList();

        int filmSayisi = etkinlikler.OfType<SinemaFilmi>().Count();
        int tiyatroSayisi = etkinlikler.OfType<TiyatroOyunu>().Count();

        _lblKpiEtkinlik.Text = $"{filmSayisi} Film • {tiyatroSayisi} Oyun";
        _lblKpiSeans.Text = $"{seanslar.Count} Seans";
        _lblKpiBilet.Text = $"{aktifBiletler.Count} Bilet";
        _lblKpiCiro.Text = $"{aktifBiletler.Sum(b => b.OdenenTutar):C2}";

        _lblDashboardDurum.Text = etkinlikler.Count > 0
            ? $"🟢 Canlı Sistem Senkronize  •  🎬 {filmSayisi} Güncel Türkiye Filmi  •  🎭 {tiyatroSayisi} Güncel Tiyatro Oyunu  •  📅 {seanslar.Count} Aktif Seans"
            : "⏳ Güncel Türkiye sinema filmleri ve tiyatro repertuvarı yükleniyor...";

        // 1. Sol Grafik: Satış varsa Eser Bazlı Ciro, henüz satış yoksa Güncel Vizyon/Sahne Bilet Fiyatları
        _chartCiro.Series.Clear();
        _chartCiro.Titles.Clear();
        _chartCiro.Legend.Visibility = DefaultBoolean.False;
        var seriCiro = new Series("Tutar", ViewType.Bar);

        if (aktifBiletler.Count > 0)
        {
            var ciroVeri = aktifBiletler
                .GroupBy(b => b.Seans?.Etkinlik?.Baslik ?? "Diğer")
                .Select(g => new { Ad = g.Key, Tutar = g.Sum(x => x.OdenenTutar) })
                .OrderByDescending(x => x.Tutar)
                .Take(8)
                .ToList();

            foreach (var x in ciroVeri)
                seriCiro.Points.Add(new SeriesPoint(KisaAd(x.Ad, 18), (double)x.Tutar));

            _chartCiro.Titles.Add(new ChartTitle { Text = "Eser Bazlı Toplam Gişe Cirosu (₺)", TextColor = RenkAltinAcik, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
        }
        else
        {
            foreach (var e in etkinlikler.Take(8))
                seriCiro.Points.Add(new SeriesPoint(KisaAd(e.Baslik, 18), (double)e.FiyatHesapla(BiletTipi.Tam)));

            if (seriCiro.Points.Count == 0)
                seriCiro.Points.Add(new SeriesPoint("Yükleniyor...", 0));

            _chartCiro.Titles.Add(new ChartTitle { Text = "Güncel Vizyon & Sahne Tam Bilet Fiyatları (₺)", TextColor = RenkAltinAcik, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
        }

        seriCiro.LabelsVisibility = DefaultBoolean.True;
        seriCiro.Label.TextPattern = "{V:C0}";
        if (seriCiro.View is BarSeriesView bv) bv.ColorEach = true;
        _chartCiro.Series.Add(seriCiro);

        // 2. Sağ Grafik: Satış varsa Bilet Türü Dağılımı, yoksa Güncel Sinema vs Tiyatro Katalog Dağılımı
        _chartTip.Series.Clear();
        _chartTip.Titles.Clear();
        var seriTip = new Series("Dağılım", ViewType.Doughnut);

        if (aktifBiletler.Count > 0)
        {
            foreach (var g in aktifBiletler.GroupBy(b => b.BiletTipi.ToString()))
                seriTip.Points.Add(new SeriesPoint(g.Key, g.Count()));

            _chartTip.Titles.Add(new ChartTitle { Text = "Satılan Bilet Türü Dağılımı", TextColor = RenkAltinAcik, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
        }
        else
        {
            if (filmSayisi > 0) seriTip.Points.Add(new SeriesPoint("🎬 Sinema Filmleri", filmSayisi));
            if (tiyatroSayisi > 0) seriTip.Points.Add(new SeriesPoint("🎭 Tiyatro Oyunları", tiyatroSayisi));
            if (seriTip.Points.Count == 0) seriTip.Points.Add(new SeriesPoint("Yükleniyor", 1));

            _chartTip.Titles.Add(new ChartTitle { Text = "Güncel Sinema & Tiyatro Oranı", TextColor = RenkAltinAcik, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
        }

        seriTip.Label.TextPattern = "{A}: {V} ({VP:P0})";
        _chartTip.Series.Add(seriTip);

        // 3. Yatay Salon Doluluk ProgressBarControl Kartları (Tıklayınca doğrudan o seansın Bilet Satışı açılır!)
        _flpDoluluk.SuspendLayout();
        _flpDoluluk.Controls.Clear();
        foreach (var s in seanslar)
        {
            if (s.Etkinlik == null || s.Salon == null) continue;
            int dolu = s.Biletler.Count(b => !b.IptalEdildiMi);
            int kap = Math.Max(1, s.Salon.ToplamKapasite);
            int yuzde = (int)Math.Round(dolu * 100.0 / kap);
            string ikon = s.Etkinlik is TiyatroOyunu ? "🎭" : "🎬";

            var kart = new PanelControl { Width = 290, Height = 74, Margin = new Padding(4, 2, 8, 2), Padding = new Padding(10, 6, 10, 6), Cursor = Cursors.Hand };
            var lbl = new LabelControl { Text = $"{ikon} {s.Etkinlik.Baslik} ({s.SeansTarihi:dd.MM} {s.SeansSaati} • {dolu}/{kap})", Dock = DockStyle.Top, Height = 22, AutoSizeMode = LabelAutoSizeMode.None, Cursor = Cursors.Hand };
            lbl.Appearance.Font = new Font("Segoe UI Semibold", 8.5F);
            var bar = new ProgressBarControl { Dock = DockStyle.Bottom, Height = 24, EditValue = yuzde, Cursor = Cursors.Hand };
            bar.Properties.ShowTitle = true;
            bar.Properties.PercentView = true;

            void SeansaGit(object? senderObj, EventArgs ev)
            {
                for (int i = 0; i < _cmbSatisSeans.Properties.Items.Count; i++)
                {
                    if (_cmbSatisSeans.Properties.Items[i] is SeansSecimElemani el && el.Seans.Id == s.Id)
                    {
                        _cmbSatisSeans.SelectedIndex = i;
                        break;
                    }
                }
                _navFrame.SelectedPageIndex = 1;
                _lblSayfaBaslik.Text = "🎟️  Gişe & İnteraktif Koltuk Sahnesi";
            }

            kart.Click += SeansaGit;
            lbl.Click += SeansaGit;
            bar.Click += SeansaGit;

            kart.Controls.Add(lbl);
            kart.Controls.Add(bar);
            _flpDoluluk.Controls.Add(kart);
        }
        _flpDoluluk.ResumeLayout();
    }

    private static string KisaAd(string metin, int maxUzunluk)
        => metin.Length <= maxUzunluk ? metin : metin[..(maxUzunluk - 1)] + "…";

    private async Task AktifSeansAfisiniYukleAsync()
    {
        if (_cmbSatisSeans.SelectedItem is not SeansSecimElemani secili || secili.Seans.Etkinlik == null)
            return;

        var e = secili.Seans.Etkinlik;
        int dolu = secili.Seans.Biletler.Count(b => !b.IptalEdildiMi);
        int kap = secili.Seans.Salon?.ToplamKapasite ?? 0;

        _lblSeansOzet.Text = $"★ {e.Puan:F1}/10  •  {e.EtkinlikKategoriAdi} ({e.Tur}, {e.SureDakika} dk)  •  Doluluk: {dolu}/{kap}  •  Tam: {e.FiyatHesapla(BiletTipi.Tam):C0} | Öğr: {e.FiyatHesapla(BiletTipi.Ogrenci):C0} | VIP: {e.FiyatHesapla(BiletTipi.VIP):C0}";
        _aktifSeansAfisGorseli = await _vizyonApi.EtkinlikAfisiGetirAsync(e, 140, 200);
        _pnlGorselBiletFisi.Invalidate();
    }

    private async Task AfisGalerisiniCizAsync(List<Etkinlik> tumEtkinlikler)
    {
        IEnumerable<Etkinlik> filtreli = _vitrinFiltre switch
        {
            "Sinema" => tumEtkinlikler.OfType<SinemaFilmi>(),
            "Tiyatro" => tumEtkinlikler.OfType<TiyatroOyunu>(),
            _ => tumEtkinlikler
        };

        _flpAfisGaleri.SuspendLayout();
        _flpAfisGaleri.Controls.Clear();
        _vitrinKartlari.Clear();

        var yuklenecekler = new List<(Etkinlik Etkinlik, PictureBox Pic)>();

        foreach (var e in filtreli)
        {
            bool tiyatro = e is TiyatroOyunu;
            var kart = new PanelControl
            {
                Width = 192,
                Height = 315,
                Margin = new Padding(10),
                Padding = new Padding(8),
                Cursor = Cursors.Hand,
                Tag = e
            };

            var pic = new PictureBox
            {
                Dock = DockStyle.Top,
                Height = 225,
                SizeMode = PictureBoxSizeMode.Zoom,
                Cursor = Cursors.Hand,
                Image = VizyonKatalogApiServisi.SanatsalAfisCiz(e, 176, 225)
            };

            var lblAd = new LabelControl
            {
                Text = e.Baslik,
                Dock = DockStyle.Top,
                Height = 32,
                AutoSizeMode = LabelAutoSizeMode.None,
                Cursor = Cursors.Hand
            };
            lblAd.Appearance.Font = new Font("Segoe UI Semibold", 9.2F);
            lblAd.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            lblAd.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            lblAd.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

            var lblAlt = new LabelControl
            {
                Text = $"{(tiyatro ? "🎭 Tiyatro" : "🎬 Sinema")}  •  ★ {e.Puan:F1}  •  {e.TabanFiyat:C0}",
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Cursor = Cursors.Hand
            };
            lblAlt.Appearance.ForeColor = tiyatro ? Color.FromArgb(251, 113, 133) : RenkAltinAcik;
            lblAlt.Appearance.Font = new Font("Segoe UI", 8.2F, FontStyle.Bold);
            lblAlt.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            lblAlt.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            void Sec(object? s, EventArgs ev)
            {
                _seciliVitrinEtkinligi = e;
                foreach (var kv in _vitrinKartlari)
                    kv.Value.BorderStyle = kv.Key == e.Id ? BorderStyles.Simple : BorderStyles.Default;

                _lblSeciliEserBilgi.Text = $"✅ Seçili Eser: {e.OzetBilgiGetir()}   |   Öğrenci: {e.FiyatHesapla(BiletTipi.Ogrenci):C2}  •  VIP: {e.FiyatHesapla(BiletTipi.VIP):C2}";
            }

            void CiftTik(object? s, EventArgs ev)
            {
                Sec(s, ev);
                BtnVitrinDuzenle_Click(s, ev);
            }

            kart.Click += Sec; pic.Click += Sec; lblAd.Click += Sec; lblAlt.Click += Sec;
            kart.DoubleClick += CiftTik; pic.DoubleClick += CiftTik; lblAd.DoubleClick += CiftTik;

            kart.Controls.Add(lblAlt);
            kart.Controls.Add(lblAd);
            kart.Controls.Add(pic);

            _flpAfisGaleri.Controls.Add(kart);
            _vitrinKartlari[e.Id] = kart;
            yuklenecekler.Add((e, pic));
        }

        _flpAfisGaleri.ResumeLayout();

        foreach (var (etk, pic) in yuklenecekler)
        {
            if (pic.IsDisposed) continue;
            var img = await _vizyonApi.EtkinlikAfisiGetirAsync(etk, 176, 225);
            if (!pic.IsDisposed) pic.Image = img;
        }
    }

    private void KoltukHaritasiniCiz()
    {
        _pnlKoltukHaritasi.SuspendLayout();
        _pnlKoltukHaritasi.Controls.Clear();

        if (_cmbSatisSeans.SelectedItem is not SeansSecimElemani secili || secili.Seans.Salon == null)
        {
            _pnlKoltukHaritasi.ResumeLayout();
            return;
        }

        var salon = secili.Seans.Salon;
        var harita = _servis.SeansKoltukHaritasiGetir(secili.Seans.Id);

        _pnlKoltukHaritasi.RowCount = salon.SiraSayisi;
        _pnlKoltukHaritasi.ColumnCount = salon.SiraBasiKoltuk;
        _pnlKoltukHaritasi.RowStyles.Clear();
        _pnlKoltukHaritasi.ColumnStyles.Clear();

        for (int r = 0; r < salon.SiraSayisi; r++) _pnlKoltukHaritasi.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / salon.SiraSayisi));
        for (int c = 0; c < salon.SiraBasiKoltuk; c++) _pnlKoltukHaritasi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / salon.SiraBasiKoltuk));

        for (int r = 0; r < salon.SiraSayisi; r++)
        {
            char siraHarfi = (char)('A' + r);
            for (int c = 1; c <= salon.SiraBasiKoltuk; c++)
            {
                string kod = $"{siraHarfi}{c}";
                Bilet? mevcut = harita.GetValueOrDefault(kod);
                bool dolu = mevcut != null;
                bool seciliMi = string.Equals(_secilenKoltukKodu, kod, StringComparison.OrdinalIgnoreCase);
                int solBosluk = (c == (salon.SiraBasiKoltuk / 2) + 1) ? 18 : 5;

                var btn = new SimpleButton
                {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(solBosluk, 6, 5, 6),
                    Tag = kod,
                    Cursor = Cursors.Hand
                };
                btn.Appearance.Font = new Font("Segoe UI", 8.8F, FontStyle.Bold);
                btn.Appearance.Options.UseBackColor = true;
                btn.Appearance.Options.UseForeColor = true;

                if (dolu)
                {
                    btn.Text = $"{kod}\nDOLU";
                    btn.Appearance.BackColor = Color.FromArgb(159, 18, 57);
                    btn.Appearance.ForeColor = Color.FromArgb(254, 205, 211);
                    btn.Click += (_, _) =>
                    {
                        XtraMessageBox.Show(
                            $"Koltuk: {kod}\nBilet: {mevcut!.BiletKodu}\nİzleyici: {mevcut.Musteri?.AdSoyad}\nKampanya: {mevcut.UygulananKampanya}\nTutar: {mevcut.OdenenTutar:C2}",
                            "Dolu Koltuk", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    };
                }
                else if (seciliMi)
                {
                    btn.Text = $"⭐ {kod}\nSEÇİLİ";
                    btn.Appearance.BackColor = RenkAltin;
                    btn.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
                }
                else
                {
                    bool vip = r == 0;
                    btn.Text = vip ? $"👑 {kod}" : $"💺 {kod}";
                    btn.Appearance.BackColor = vip ? Color.FromArgb(30, 64, 175) : Color.FromArgb(6, 95, 70);
                    btn.Appearance.ForeColor = Color.White;
                    btn.Click += (s, _) =>
                    {
                        _secilenKoltukKodu = (string)((SimpleButton)s!).Tag!;
                        if (vip) _cmbBiletTipi.SelectedItem = BiletTipi.VIP;
                        KoltukHaritasiniCiz();
                        KampanyaDurumunuGuncelle();
                        _pnlGorselBiletFisi.Invalidate();
                    };
                }

                _pnlKoltukHaritasi.Controls.Add(btn, c - 1, r);
            }
        }

        _pnlKoltukHaritasi.ResumeLayout();
    }

    // =========================================================================
    // KAMPANYA (STRATEGY) & OLAY İŞLEYİCİLER
    // =========================================================================
    private IndirimSonucu? AktifIndirimSonucunuHesapla(Seans? seans, Musteri? musteri, BiletTipi biletTipi)
    {
        if (seans?.Etkinlik == null) return null;
        if (_cmbKampanya.SelectedItem is KampanyaSecimElemani secim)
            _indirimYoneticisi.StratejiBelirle(secim.Strateji);
        return _indirimYoneticisi.Hesapla(seans.Etkinlik.FiyatHesapla(biletTipi), seans, musteri, biletTipi);
    }

    private Musteri? AktifOnizlemeMusterisiGetir()
    {
        if (!_tsHizliMusteri.IsOn)
            return (_cmbSatisMusteri.SelectedItem as MusteriSecimElemani)?.Musteri;

        // Hızlı modda girilen ad mevcut kayıtlı bir üyeyle eşleşiyorsa sadakat indirimi önizlemesi için onu döndür
        string yazilanAd = _txtHizliMusteriAd.Text.Trim();
        if (yazilanAd.Length >= 3)
        {
            foreach (var item in _cmbSatisMusteri.Properties.Items)
            {
                if (item is MusteriSecimElemani m && string.Equals(m.Musteri.AdSoyad, yazilanAd, StringComparison.OrdinalIgnoreCase))
                    return m.Musteri;
            }
        }
        return null;
    }

    private void KampanyaDurumunuGuncelle()
    {
        var sonuc = AktifIndirimSonucunuHesapla(
            (_cmbSatisSeans.SelectedItem as SeansSecimElemani)?.Seans,
            AktifOnizlemeMusterisiGetir(),
            (BiletTipi)(_cmbBiletTipi.SelectedItem ?? BiletTipi.Tam));

        if (sonuc == null) { _lblKampanyaDurum.Text = string.Empty; return; }
        _lblKampanyaDurum.Appearance.ForeColor = sonuc.KampanyaUygulandiMi ? Color.FromArgb(52, 211, 153) : RenkAltinAcik;
        _lblKampanyaDurum.Text = sonuc.BilgilendirmeNotu;
    }

    private void BtnBiletKes_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_cmbSatisSeans.SelectedItem is not SeansSecimElemani seansEl) throw new InvalidOperationException("Lütfen bir seans seçin.");
            if (string.IsNullOrWhiteSpace(_secilenKoltukKodu)) throw new InvalidOperationException("Lütfen sol sahneden boş bir koltuğa tıklayın.");

            var tip = (BiletTipi)(_cmbBiletTipi.SelectedItem ?? BiletTipi.Tam);
            var strateji = (_cmbKampanya.SelectedItem as KampanyaSecimElemani)?.Strateji;

            int musteriId;
            if (_tsHizliMusteri.IsOn)
            {
                var hizliMusteri = _servis.HizliMusteriBulVeyaOlustur(
                    _txtHizliMusteriAd.Text,
                    _txtHizliMusteriTel.Text,
                    tip == BiletTipi.Ogrenci);
                musteriId = hizliMusteri.Id;
            }
            else
            {
                if (_cmbSatisMusteri.SelectedItem is not MusteriSecimElemani musteriEl)
                    throw new InvalidOperationException("Lütfen listeden bir izleyici seçin.");
                musteriId = musteriEl.Musteri.Id;
            }

            var bilet = _servis.BiletSat(seansEl.Seans.Id, musteriId, _secilenKoltukKodu, tip, strateji);

            _secilenKoltukKodu = string.Empty;
            _txtHizliMusteriAd.Text = string.Empty;
            _txtHizliMusteriTel.Text = string.Empty;
            TumVerileriYenile();

            var cevap = XtraMessageBox.Show(
                $"🎟️ Bilet başarıyla kesildi!\n\nKod: {bilet.BiletKodu}  |  Koltuk: {bilet.KoltukNo}\nKampanya: {bilet.UygulananKampanya}\nÖdenen Tutar: {bilet.OdenenTutar:C2}\n\nVIP Bilet Çıktısını (Yazdır / PDF / PNG) şimdi açmak ister misiniz?",
                "Satış Tamamlandı", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

            if (cevap == DialogResult.Yes)
            {
                var detay = _servis.TumBiletleriDetayliGetir().FirstOrDefault(b => b.Id == bilet.Id);
                if (detay != null)
                {
                    using var onizleme = new BiletOnizlemeForm(detay);
                    onizleme.ShowDialog(this);
                }
            }
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnQrBiletYazdir_Click(object? sender, EventArgs e)
    {
        try
        {
            object? idObj = _gvBiletler.GetFocusedRowCellValue("Id");
            if (idObj == null) throw new InvalidOperationException("Lütfen tablodan bir bilet seçin.");
            var bilet = _servis.TumBiletleriDetayliGetir().FirstOrDefault(b => b.Id == Convert.ToInt32(idObj))
                ?? throw new KeyNotFoundException("Bilet bulunamadı.");
            using var onizleme = new BiletOnizlemeForm(bilet);
            onizleme.ShowDialog(this);
        }
        catch (Exception ex) { XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void BtnExcelRapor_Click(object? sender, EventArgs e)
    {
        using var sfd = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"GiseRaporu_{DateTime.Now:yyyyMMdd_HHmm}.xlsx" };
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            _gridBiletler.ExportToXlsx(sfd.FileName);
            XtraMessageBox.Show($"Excel raporu kaydedildi:\n{sfd.FileName}", "Hazır", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void BtnPdfRapor_Click(object? sender, EventArgs e)
    {
        using var sfd = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = $"GiseRaporu_{DateTime.Now:yyyyMMdd_HHmm}.pdf" };
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            _gridBiletler.ExportToPdf(sfd.FileName);
            XtraMessageBox.Show($"PDF raporu kaydedildi:\n{sfd.FileName}", "Hazır", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void BtnBiletIptal_Click(object? sender, EventArgs e)
    {
        try
        {
            object? idObj = _gvBiletler.GetFocusedRowCellValue("Id");
            if (idObj == null) throw new InvalidOperationException("Lütfen iptal edilecek bileti seçin.");
            if (XtraMessageBox.Show("Seçili bileti iptal etmek istiyor musunuz?", "İptal Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _servis.BiletIptalEt(Convert.ToInt32(idObj));
                TumVerileriYenile();
            }
        }
        catch (Exception ex) { XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void BtnYeniEserAc_Click(object? sender, EventArgs e)
    {
        using var frm = new EtkinlikDuzenleForm();
        if (frm.ShowDialog(this) == DialogResult.OK && frm.OlusturulanEtkinlik != null)
        {
            _servis.EtkinlikEkle(frm.OlusturulanEtkinlik);
            TumVerileriYenile();
        }
    }

    private void BtnVitrinDuzenle_Click(object? sender, EventArgs e)
    {
        if (_seciliVitrinEtkinligi == null)
        {
            XtraMessageBox.Show("Lütfen önce vitrinden bir film veya tiyatro afişine tıklayın.", "Seçim Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var frm = new EtkinlikDuzenleForm(_seciliVitrinEtkinligi);
        if (frm.ShowDialog(this) == DialogResult.OK && frm.OlusturulanEtkinlik != null)
        {
            _servis.EtkinlikGuncelle(frm.OlusturulanEtkinlik);
            TumVerileriYenile();
        }
    }

    private void BtnVitrinSil_Click(object? sender, EventArgs e)
    {
        if (_seciliVitrinEtkinligi == null)
        {
            XtraMessageBox.Show("Lütfen önce silmek istediğiniz afişe tıklayın.", "Seçim Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (XtraMessageBox.Show($"'{_seciliVitrinEtkinligi.Baslik}' eserini ve seanslarını silmek istiyor musunuz?", "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            _servis.EtkinlikSil(_seciliVitrinEtkinligi.Id);
            _seciliVitrinEtkinligi = null;
            TumVerileriYenile();
        }
    }

    private void BtnInternetPenceresiAc_Click(object? sender, EventArgs e)
    {
        using var frm = new InternetFilmCekForm();
        frm.ShowDialog(this);
        if (frm.DegisiklikYapildiMi)
            TumVerileriYenile();
    }

    private async Task CanliVizyonSenkronizeEtAsync(bool sessiz)
    {
        try
        {
            if (!sessiz) Cursor = Cursors.WaitCursor;
            var (eklenenFilm, eklenenTiyatro) = await _vizyonApi.CanliVizyonuVeritabaninaSenkronizeEtAsync(_servis, maksimumYeniFilm: 8, maksimumYeniTiyatro: 6);
            int toplamEklenen = eklenenFilm + eklenenTiyatro;

            if (toplamEklenen > 0)
            {
                TumVerileriYenile();
                _lblSeciliEserBilgi.Text = $"🌐 Canlı vizyon akışından {eklenenFilm} güncel sinema filmi ve {eklenenTiyatro} güncel tiyatro oyunu otomatik olarak eklendi!";
            }

            if (!sessiz)
            {
                XtraMessageBox.Show(
                    toplamEklenen > 0
                        ? $"Canlı Türkiye vizyon ve tiyatro repertuvarından {eklenenFilm} güncel sinema filmi ve {eklenenTiyatro} sahnedeki tiyatro oyunu eklendi, seansları otomatik planlandı!"
                        : "Güncel sinema filmleri ve tiyatro oyunları zaten sisteminizde mevcut (tüm liste güncel).",
                    "Canlı Vizyon & Sahne Senkronizasyonu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            if (!sessiz)
                XtraMessageBox.Show($"Canlı vizyon listesi çekilirken bağlantı hatası oluştu:\n{ex.Message}", "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!sessiz) Cursor = Cursors.Default;
        }
    }

    private void BtnSalonEkle_Click(object? sender, EventArgs e)
    {
        try
        {
            var salon = new Salon { SalonAdi = _txtSalonAdi.Text, SalonTipi = _cmbSalonTipi.SelectedItem?.ToString() ?? "Sinema Salonu", SiraSayisi = (int)_numSira.Value, SiraBasiKoltuk = (int)_numKoltuk.Value };
            _servis.SalonEkle(salon);
            _txtSalonAdi.Text = string.Empty;
            TumVerileriYenile();
        }
        catch (Exception ex) { XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void BtnSeansEkle_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_cmbSeansEtkinlik.SelectedItem is not EtkinlikSecimElemani etk) throw new InvalidOperationException("Etkinlik seçin.");
            if (_cmbSeansSalon.SelectedItem is not SalonSecimElemani sal) throw new InvalidOperationException("Salon seçin.");
            _servis.SeansEkle(etk.Etkinlik.Id, sal.Salon.Id, _dtpSeansTarihi.DateTime, _txtSeansSaati.Text);
            TumVerileriYenile();
        }
        catch (Exception ex) { XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void BtnSeansSil_Click(object? sender, EventArgs e)
    {
        try
        {
            object? idObj = _gvSeanslar.GetFocusedRowCellValue("Id");
            if (idObj == null) throw new InvalidOperationException("Silinecek seansı seçin.");
            _servis.SeansSil(Convert.ToInt32(idObj));
            TumVerileriYenile();
        }
        catch (Exception ex) { XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void BtnMusteriEkle_Click(object? sender, EventArgs e)
    {
        try
        {
            var m = new Musteri { AdSoyad = _txtMusteriAd.Text, Telefon = _txtMusteriTel.Text, EPosta = _txtMusteriEPosta.Text, OgrenciMi = _chkMusteriOgrenci.Checked };
            _servis.MusteriEkle(m);
            _txtMusteriAd.Text = _txtMusteriTel.Text = _txtMusteriEPosta.Text = string.Empty;
            TumVerileriYenile();
        }
        catch (Exception ex) { XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private async Task AiOneriCalistirAsync(string soru)
    {
        _rtbAiYanit.Text = "⏳ Yapay zeka kültür-sanat asistanı analiz ediyor...";
        _rtbAiYanit.Text = await _aiAsistan.OneriUretAsync(soru, _servis.TumEtkinlikleriGetir());
    }

    private void BtnGiseAnaliz_Click(object? sender, EventArgs e)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("📈 YAPAY ZEKA GİŞE DOLULUK VE SEANS PERFORMANS RAPORU");
        sb.AppendLine(new string('═', 64));
        foreach (var s in _servis.TumSeanslariDetayliGetir())
        {
            if (s.Etkinlik == null || s.Salon == null) continue;
            int satilan = s.Biletler.Count(b => !b.IptalEdildiMi);
            sb.AppendLine($"📅 {s.SeansTarihi:dd.MM.yyyy} {s.SeansSaati}  |  {s.Salon.SalonAdi}");
            sb.AppendLine(_aiAsistan.EtkinlikOzetVeAnalizOlustur(s.Etkinlik, satilan, s.Salon.ToplamKapasite));
            sb.AppendLine(new string('─', 64));
        }
        _rtbAiYanit.Text = sb.ToString();
    }

    // =========================================================================
    // YARDIMCI DEVEXPRESS FABRİKA METOTLARI
    // =========================================================================
    private static PanelControl KartOlustur(string? baslik = null)
    {
        var pnl = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };
        if (!string.IsNullOrWhiteSpace(baslik))
        {
            var lbl = new LabelControl { Text = baslik, Dock = DockStyle.Top, Height = 26, AutoSizeMode = LabelAutoSizeMode.None };
            lbl.Appearance.ForeColor = RenkAltinAcik;
            lbl.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            pnl.Controls.Add(lbl);
        }
        return pnl;
    }

    private static (GridControl, GridView) OlusturDxGrid(bool arama, bool gruplama, bool altToplam)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.ReadOnly = true;
        view.OptionsView.ShowGroupPanel = gruplama;
        view.OptionsView.ShowFooter = altToplam;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.OptionsFind.AlwaysVisible = arama;
        view.OptionsFind.FindNullPrompt = "Hızlı ara...";
        view.GroupPanelText = "Gruplamak için bir sütunu buraya sürükleyin";
        view.RowHeight = 32;
        return (grid, view);
    }

    private static ComboBoxEdit OlusturDxCombo()
    {
        var c = new ComboBoxEdit();
        c.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        return c;
    }

    private static SpinEdit OlusturDxSpin(decimal min, decimal max, decimal val, int dec)
    {
        var s = new SpinEdit { Value = val };
        s.Properties.MinValue = min;
        s.Properties.MaxValue = max;
        s.Properties.IsFloatValue = dec > 0;
        return s;
    }

    private static LabelControl Etiket(string metin, bool vurgu = false)
    {
        var l = new LabelControl { Text = metin, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
        l.Appearance.ForeColor = vurgu ? RenkAltinAcik : RenkMetinGri;
        l.Appearance.Font = new Font("Segoe UI", 9F, vurgu ? FontStyle.Bold : FontStyle.Regular);
        l.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        return l;
    }

    private static SimpleButton OlusturDxButon(string metin, Color arkaPlan, Color? yazi = null)
    {
        var b = new SimpleButton { Text = metin, Dock = DockStyle.Fill, Cursor = Cursors.Hand, Margin = new Padding(4, 2, 4, 2) };
        b.Appearance.BackColor = arkaPlan;
        b.Appearance.ForeColor = yazi ?? Color.White;
        b.Appearance.Font = new Font("Segoe UI Semibold", 9.2F);
        b.Appearance.Options.UseBackColor = true;
        b.Appearance.Options.UseForeColor = true;
        return b;
    }

    private static void SatirEkle(TableLayoutPanel tbl, int satir, string etiket, Control kontrol)
    {
        tbl.Controls.Add(Etiket(etiket), 0, satir);
        kontrol.Dock = DockStyle.Fill;
        kontrol.Margin = new Padding(0, 4, 0, 4);
        tbl.Controls.Add(kontrol, 1, satir);
    }

    private sealed record SeansSecimElemani(Seans Seans) { public override string ToString() => Seans.SeansEtiketi; }
    private sealed record MusteriSecimElemani(Musteri Musteri) { public override string ToString() => $"{Musteri.AdSoyad} ({(Musteri.OgrenciMi ? "Öğrenci" : "Tam")})"; }
    private sealed record EtkinlikSecimElemani(Etkinlik Etkinlik) { public override string ToString() => $"[{Etkinlik.EtkinlikKategoriAdi}] {Etkinlik.Baslik}"; }
    private sealed record SalonSecimElemani(Salon Salon) { public override string ToString() => $"{Salon.SalonAdi} ({Salon.ToplamKapasite} Koltuk)"; }
    private sealed record KampanyaSecimElemani(IIndirimStratejisi Strateji) { public override string ToString() => Strateji.KampanyaAdi; }
}
