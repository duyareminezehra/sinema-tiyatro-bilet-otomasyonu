using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaTiyatroOtomasyon.Models;
using SinemaTiyatroOtomasyon.Services;

namespace SinemaTiyatroOtomasyon.Forms;

/// <summary>
/// Yeni Sinema Filmi veya Tiyatro Oyunu eklemek/düzenlemek için sade DevExpress XtraForm penceresi.
/// Ana vitrin ekranını form kalabalığından kurtarır.
/// </summary>
public class EtkinlikDuzenleForm : XtraForm
{
    private readonly VizyonKatalogApiServisi _vizyonApi = new();
    private readonly Etkinlik? _mevcutEtkinlik;
    private string _afisUrl = string.Empty;

    private readonly PictureBox _picAfis = new() { SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _cmbTip = new();
    private readonly TextEdit _txtBaslik = new();
    private readonly TextEdit _txtTur = new() { Text = "Bilim Kurgu / Dram" };
    private readonly SpinEdit _numSure = new() { Value = 120 };
    private readonly SpinEdit _numFiyat = new() { Value = 180 };
    private readonly SpinEdit _numYas = new() { Value = 13 };
    private readonly SpinEdit _numPuan = new() { Value = 8.2M };
    private readonly TextEdit _txtYonetmenYazar = new();
    private readonly TextEdit _txtTopluluk = new() { Text = "Şehir Tiyatroları" };
    private readonly CheckEdit _chkOzellik1 = new() { Text = "3D Projeksiyon (+40 ₺)" };
    private readonly CheckEdit _chkOzellik2 = new() { Text = "Altyazılı Gösterim" };
    private readonly MemoEdit _txtAciklama = new();

    public Etkinlik? OlusturulanEtkinlik { get; private set; }

    public EtkinlikDuzenleForm(Etkinlik? mevcut = null)
    {
        _mevcutEtkinlik = mevcut;
        Text = mevcut == null ? "Yeni Sinema Filmi / Tiyatro Oyunu Ekle" : $"Düzenle — {mevcut.Baslik}";
        Size = new Size(760, 560);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        KontrolleriHazirla();
        ArayuzuKur();

        if (mevcut != null)
            MevcutVeriyiYukle(mevcut);
    }

    private void KontrolleriHazirla()
    {
        _cmbTip.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbTip.Properties.Items.AddRange(new object[] { "Sinema Filmi", "Tiyatro Oyunu" });
        _cmbTip.SelectedIndex = 0;
        _cmbTip.SelectedIndexChanged += (_, _) =>
        {
            bool sinemaMi = _cmbTip.SelectedIndex == 0;
            _chkOzellik1.Text = sinemaMi ? "3D Projeksiyon (+40 ₺)" : "Müzikal Oyun (+60 ₺)";
            _chkOzellik2.Text = sinemaMi ? "Altyazılı Gösterim" : "2 Perdeli Klasik";
            _txtTopluluk.Enabled = !sinemaMi;
        };

        _numSure.Properties.MinValue = 15;
        _numSure.Properties.MaxValue = 400;
        _numSure.Properties.IsFloatValue = false;

        _numFiyat.Properties.MinValue = 20;
        _numFiyat.Properties.MaxValue = 5000;
        _numFiyat.Properties.EditMask = "n2";

        _numYas.Properties.MinValue = 0;
        _numYas.Properties.MaxValue = 21;
        _numYas.Properties.IsFloatValue = false;

        _numPuan.Properties.MinValue = 1;
        _numPuan.Properties.MaxValue = 10;
        _numPuan.Properties.Increment = 0.1M;
        _numPuan.Properties.EditMask = "n1";

        _chkOzellik1.Properties.AutoWidth = true;
        _chkOzellik2.Properties.AutoWidth = true;
        _txtTopluluk.Enabled = false;
    }

    private void ArayuzuKur()
    {
        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(18)
        };
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        var pnlPoster = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(8), Margin = new Padding(0, 0, 14, 0) };
        pnlPoster.Controls.Add(_picAfis);
        ana.Controls.Add(pnlPoster, 0, 0);

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 9
        };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 8; i++) form.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        form.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        SatirEkle(form, 0, "Eser Tipi", _cmbTip);
        SatirEkle(form, 1, "Eser Başlığı", _txtBaslik);
        SatirEkle(form, 2, "Tür", _txtTur);

        var pnlSayilar1 = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        pnlSayilar1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        pnlSayilar1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        pnlSayilar1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        _numSure.Dock = DockStyle.Fill;
        _numFiyat.Dock = DockStyle.Fill;
        pnlSayilar1.Controls.Add(_numSure, 0, 0);
        pnlSayilar1.Controls.Add(new LabelControl { Text = "Fiyat (₺)", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None }, 1, 0);
        pnlSayilar1.Controls.Add(_numFiyat, 2, 0);
        SatirEkle(form, 3, "Süre (dk)", pnlSayilar1);

        var pnlSayilar2 = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        pnlSayilar2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        pnlSayilar2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        pnlSayilar2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        _numYas.Dock = DockStyle.Fill;
        _numPuan.Dock = DockStyle.Fill;
        pnlSayilar2.Controls.Add(_numYas, 0, 0);
        pnlSayilar2.Controls.Add(new LabelControl { Text = "Puan (1-10)", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None }, 1, 0);
        pnlSayilar2.Controls.Add(_numPuan, 2, 0);
        SatirEkle(form, 4, "Yaş Sınırı", pnlSayilar2);

        SatirEkle(form, 5, "Yönetmen / Yazar", _txtYonetmenYazar);
        SatirEkle(form, 6, "Tiyatro Topluluğu", _txtTopluluk);

        var pnlChk = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0) };
        pnlChk.Controls.AddRange(new Control[] { _chkOzellik1, _chkOzellik2 });
        SatirEkle(form, 7, "Özel Format", pnlChk);

        SatirEkle(form, 8, "Konu Özeti", _txtAciklama);

        ana.Controls.Add(form, 1, 0);

        // Alt Kaydet / İptal Barı
        var altBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 0)
        };

        var btnKaydet = new SimpleButton { Text = "💾 Kaydet", Size = new Size(135, 38) };
        btnKaydet.Appearance.BackColor = Color.FromArgb(245, 158, 11);
        btnKaydet.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        btnKaydet.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnKaydet.Appearance.Options.UseBackColor = true;
        btnKaydet.Appearance.Options.UseForeColor = true;
        btnKaydet.Click += BtnKaydet_Click;

        var btnIptal = new SimpleButton { Text = "Vazgeç", Size = new Size(110, 38) };
        btnIptal.Click += (_, _) => DialogResult = DialogResult.Cancel;

        altBar.Controls.Add(btnKaydet);
        altBar.Controls.Add(btnIptal);
        ana.Controls.Add(altBar, 0, 1);
        ana.SetColumnSpan(altBar, 2);

        Controls.Add(ana);
    }

    private async void MevcutVeriyiYukle(Etkinlik e)
    {
        _afisUrl = e.AfisUrl;
        _txtBaslik.Text = e.Baslik;
        _txtTur.Text = e.Tur;
        _numSure.Value = Math.Clamp(e.SureDakika, 15, 400);
        _numFiyat.Value = Math.Clamp(e.TabanFiyat, 20, 5000);
        _numYas.Value = Math.Clamp(e.YasSiniri, 0, 21);
        _numPuan.Value = (decimal)Math.Clamp(e.Puan, 1.0, 10.0);
        _txtAciklama.Text = e.Aciklama;

        if (e is SinemaFilmi film)
        {
            _cmbTip.SelectedIndex = 0;
            _txtYonetmenYazar.Text = film.Yonetmen;
            _chkOzellik1.Checked = film.Format3DMi;
            _chkOzellik2.Checked = film.AltYaziliMi;
        }
        else if (e is TiyatroOyunu oyun)
        {
            _cmbTip.SelectedIndex = 1;
            _txtYonetmenYazar.Text = oyun.Yazar;
            _txtTopluluk.Text = oyun.ToplulukAdi;
            _chkOzellik1.Checked = oyun.MuzikalMi;
            _chkOzellik2.Checked = oyun.PerdeSayisi >= 2;
        }

        // Düzenlerken kalıtım tipini (Sinema/Tiyatro) sabit tut (EF Core TPH güvenliği)
        _cmbTip.Enabled = false;
        _picAfis.Image = await _vizyonApi.EtkinlikAfisiGetirAsync(e, 190, 290);
    }

    private void BtnKaydet_Click(object? sender, EventArgs e)
    {
        try
        {
            bool sinemaMi = _cmbTip.SelectedIndex == 0;
            Etkinlik sonuc = sinemaMi
                ? new SinemaFilmi
                {
                    Yonetmen = _txtYonetmenYazar.Text.Trim(),
                    Format3DMi = _chkOzellik1.Checked,
                    AltYaziliMi = _chkOzellik2.Checked
                }
                : new TiyatroOyunu
                {
                    Yazar = _txtYonetmenYazar.Text.Trim(),
                    ToplulukAdi = _txtTopluluk.Text.Trim(),
                    MuzikalMi = _chkOzellik1.Checked,
                    PerdeSayisi = _chkOzellik2.Checked ? 2 : 1
                };

            if (_mevcutEtkinlik != null)
                sonuc.Id = _mevcutEtkinlik.Id;

            sonuc.Baslik = _txtBaslik.Text;
            sonuc.Tur = _txtTur.Text.Trim();
            sonuc.SureDakika = (int)_numSure.Value;
            sonuc.TabanFiyat = _numFiyat.Value;
            sonuc.YasSiniri = (int)_numYas.Value;
            sonuc.Puan = (double)_numPuan.Value;
            sonuc.Aciklama = _txtAciklama.Text.Trim();
            sonuc.AfisUrl = _afisUrl;

            OlusturulanEtkinlik = sonuc;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static void SatirEkle(TableLayoutPanel tbl, int satir, string etiket, Control kontrol)
    {
        var lbl = new LabelControl
        {
            Text = etiket,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        tbl.Controls.Add(lbl, 0, satir);
        kontrol.Dock = DockStyle.Fill;
        kontrol.Margin = new Padding(0, 4, 0, 4);
        tbl.Controls.Add(kontrol, 1, satir);
    }
}
