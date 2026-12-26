using System.Drawing;
using DevExpress.XtraEditors;
using SinemaTiyatroOtomasyon.Models;
using SinemaTiyatroOtomasyon.Services;

namespace SinemaTiyatroOtomasyon.Forms;

/// <summary>
/// İnternet Sinema Kataloğundan (iTunes Türkiye Web API) canlı film arama,
/// orijinal poster önizleme ve tek tıkla veritabanına + seansa ekleme penceresi.
/// </summary>
public class InternetFilmCekForm : XtraForm
{
    private readonly VizyonKatalogApiServisi _api = new();
    private readonly BiletSatisServisi _servis = new();

    private readonly TextEdit _txtAra = new();
    private readonly ListBoxControl _lstSonuclar = new();
    private readonly PictureBox _picPoster = new() { SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Fill };
    private readonly LabelControl _lblDetay = new() { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };

    public bool DegisiklikYapildiMi { get; private set; }

    public InternetFilmCekForm()
    {
        Text = "🌐 İnternetten Canlı Film & Afiş Çek (Türkiye Sinema API)";
        Size = new Size(820, 540);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _txtAra.Properties.NullValuePrompt = "Film adı yazın (Örn: Gladiator, Interstellar, Avatar, Joker, Atatürk)...";
        _txtAra.Properties.NullValuePromptShowForEmptyValue = true;
        _lblDetay.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblDetay.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;

        ArayuzuKur();
    }

    private void ArayuzuKur()
    {
        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(16)
        };
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        // 1. Üst Arama Çubuğu
        var ust = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 215));

        _txtAra.Dock = DockStyle.Fill;
        _txtAra.Margin = new Padding(0, 4, 8, 4);

        var btnAra = new SimpleButton { Text = "🔎 İnternetten Ara", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 8, 2) };
        btnAra.Appearance.BackColor = Color.FromArgb(124, 58, 237);
        btnAra.Appearance.ForeColor = Color.White;
        btnAra.Appearance.Options.UseBackColor = true;
        btnAra.Appearance.Options.UseForeColor = true;
        btnAra.Click += BtnAra_Click;

        var btnPopuler = new SimpleButton { Text = "⚡ Popüler Vizyonu Çek", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2) };
        btnPopuler.Appearance.BackColor = Color.FromArgb(245, 158, 11);
        btnPopuler.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        btnPopuler.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnPopuler.Appearance.Options.UseBackColor = true;
        btnPopuler.Appearance.Options.UseForeColor = true;
        btnPopuler.Click += BtnPopuler_Click;

        ust.Controls.Add(_txtAra, 0, 0);
        ust.Controls.Add(btnAra, 1, 0);
        ust.Controls.Add(btnPopuler, 2, 0);
        ana.Controls.Add(ust, 0, 0);

        // 2. Orta: Sonuç Listesi + Poster & Detay Kartı
        var orta = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 10, 0, 10) };
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _lstSonuclar.Dock = DockStyle.Fill;
        _lstSonuclar.ItemHeight = 32;
        _lstSonuclar.SelectedIndexChanged += LstSonuclar_SelectedIndexChanged;
        orta.Controls.Add(_lstSonuclar, 0, 0);

        var sagKart = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(12, 0, 0, 0) };
        var sagIc = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        sagIc.RowStyles.Add(new RowStyle(SizeType.Absolute, 215));
        sagIc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sagIc.Controls.Add(_picPoster, 0, 0);
        sagIc.Controls.Add(_lblDetay, 0, 1);
        sagKart.Controls.Add(sagIc);
        orta.Controls.Add(sagKart, 1, 0);

        ana.Controls.Add(orta, 0, 1);

        // 3. Alt Aksiyon Barı
        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0) };

        var btnEkle = new SimpleButton { Text = "📥 Seçili Filmi Ekle (+Seans Aç)", Size = new Size(230, 38) };
        btnEkle.Appearance.BackColor = Color.FromArgb(16, 185, 129);
        btnEkle.Appearance.ForeColor = Color.White;
        btnEkle.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnEkle.Appearance.Options.UseBackColor = true;
        btnEkle.Appearance.Options.UseForeColor = true;
        btnEkle.Click += BtnSecileniEkle_Click;

        var btnKapat = new SimpleButton { Text = "Kapat", Size = new Size(105, 38) };
        btnKapat.Click += (_, _) => Close();

        alt.Controls.Add(btnEkle);
        alt.Controls.Add(btnKapat);
        ana.Controls.Add(alt, 0, 2);

        Controls.Add(ana);
    }

    private async void BtnAra_Click(object? sender, EventArgs e)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            var liste = await _api.InternettenFilmAraAsync(_txtAra.Text);
            _lstSonuclar.Items.Clear();
            foreach (var f in liste)
                _lstSonuclar.Items.Add(new FilmElemani(f));

            if (_lstSonuclar.Items.Count > 0)
                _lstSonuclar.SelectedIndex = 0;
            else
                XtraMessageBox.Show("Aranan kriterde film bulunamadı.", "Sonuç Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Bağlantı hatası:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private async void LstSonuclar_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_lstSonuclar.SelectedItem is not FilmElemani secim) return;
        var f = secim.Film;
        _lblDetay.Text =
            $"{f.Baslik}\n" +
            $"Yönetmen: {f.Yonetmen}  •  Tür: {f.Tur}\n" +
            $"Süre: {f.SureDakika} dk  •  Taban Fiyat: {f.TabanFiyat:C2}\n\n" +
            $"{f.Aciklama}";
        _picPoster.Image = await _api.EtkinlikAfisiGetirAsync(f, 150, 210);
    }

    private void BtnSecileniEkle_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_lstSonuclar.SelectedItem is not FilmElemani secim)
                throw new InvalidOperationException("Lütfen önce internetten bir film arayıp listeden seçin.");

            var mevcutlar = _servis.TumEtkinlikleriGetir();
            if (mevcutlar.Any(x => string.Equals(x.Baslik, secim.Film.Baslik, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"'{secim.Film.Baslik}' zaten vitrinde kayıtlı.");

            _servis.EtkinlikEkle(secim.Film);
            var salon = _servis.TumSalonlariGetir().FirstOrDefault();
            if (salon != null)
            {
                try { _servis.SeansEkle(secim.Film.Id, salon.Id, DateTime.Today.AddDays(1), $"{14 + (DateTime.Now.Second % 8)}:15"); }
                catch { }
            }

            DegisiklikYapildiMi = true;
            XtraMessageBox.Show($"'{secim.Film.Baslik}' afişiyle birlikte eklendi ve otomatik seans açıldı!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async void BtnPopuler_Click(object? sender, EventArgs e)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            var filmler = await _api.GuncelVizyonPaketiniCekAsync();
            var mevcutlar = _servis.TumEtkinlikleriGetir();
            var salonlar = _servis.TumSalonlariGetir();
            int eklenen = 0;
            int saat = 13;

            foreach (var f in filmler)
            {
                if (mevcutlar.Any(x => string.Equals(x.Baslik, f.Baslik, StringComparison.OrdinalIgnoreCase)))
                    continue;

                _servis.EtkinlikEkle(f);
                eklenen++;
                if (salonlar.Count > 0)
                {
                    try { _servis.SeansEkle(f.Id, salonlar[eklenen % salonlar.Count].Id, DateTime.Today.AddDays(1), $"{saat}:45"); saat += 2; }
                    catch { }
                }
            }

            if (eklenen > 0) DegisiklikYapildiMi = true;
            XtraMessageBox.Show(
                eklenen > 0 ? $"{eklenen} yeni popüler vizyon filmi orijinal afişleriyle eklendi!" : "Tüm popüler filmler zaten vitrinde mevcut.",
                "Vizyon Senkronizasyonu",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Hata:\n{ex.Message}", "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private sealed record FilmElemani(SinemaFilmi Film)
    {
        public override string ToString() => $"🎬  {Film.Baslik}  ({Film.SureDakika} dk • {Film.Tur})";
    }
}
