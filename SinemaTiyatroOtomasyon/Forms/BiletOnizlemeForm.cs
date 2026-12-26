using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using DevExpress.XtraEditors;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Forms;

/// <summary>
/// Kırmızı deneme filigranı olmadan, tertemiz VIP Sinema & Tiyatro Bilet Önizleme,
/// PNG olarak kaydetme ve Yazdırma / PDF Kaydetme (PrintDocument) penceresi.
/// </summary>
public class BiletOnizlemeForm : XtraForm
{
    private readonly Bilet _bilet;
    private readonly Bitmap _biletGorseli;

    public BiletOnizlemeForm(Bilet bilet)
    {
        _bilet = bilet;
        Text = $"🎟️ VIP Bilet Önizleme — {bilet.BiletKodu}";
        Size = new Size(880, 560);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _biletGorseli = YuksekCozunurlukluBiletCiz(bilet, 1140, 615);
        ArayuzuKur();
    }

    private void ArayuzuKur()
    {
        var ana = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(16)
        };
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Üst Aksiyon Çubuğu
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };

        var btnYazdir = new SimpleButton { Text = "🖨️  Yazdır / PDF Olarak Kaydet", Size = new Size(235, 38), Margin = new Padding(0, 2, 10, 2) };
        btnYazdir.Appearance.BackColor = Color.FromArgb(245, 158, 11);
        btnYazdir.Appearance.ForeColor = Color.FromArgb(15, 23, 42);
        btnYazdir.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnYazdir.Appearance.Options.UseBackColor = true;
        btnYazdir.Appearance.Options.UseForeColor = true;
        btnYazdir.Click += BtnYazdir_Click;

        var btnPng = new SimpleButton { Text = "🖼️  Bileti Görsel Kaydet (.PNG)", Size = new Size(220, 38), Margin = new Padding(0, 2, 10, 2) };
        btnPng.Appearance.BackColor = Color.FromArgb(16, 185, 129);
        btnPng.Appearance.ForeColor = Color.White;
        btnPng.Appearance.Font = new Font("Segoe UI Semibold", 9.5F);
        btnPng.Appearance.Options.UseBackColor = true;
        btnPng.Appearance.Options.UseForeColor = true;
        btnPng.Click += BtnPngKaydet_Click;

        var btnKapat = new SimpleButton { Text = "Kapat", Size = new Size(105, 38), Margin = new Padding(0, 2, 0, 2) };
        btnKapat.Click += (_, _) => Close();

        bar.Controls.AddRange(new Control[] { btnYazdir, btnPng, btnKapat });

        // Bilet Görsel Önizleme Alanı
        var kart = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };
        var pic = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = _biletGorseli
        };
        kart.Controls.Add(pic);

        ana.Controls.Add(bar, 0, 0);
        ana.Controls.Add(kart, 0, 1);
        Controls.Add(ana);
    }

    private void BtnYazdir_Click(object? sender, EventArgs e)
    {
        try
        {
            using var pd = new PrintDocument();
            pd.DocumentName = $"VIP_Bilet_{_bilet.BiletKodu}";
            pd.DefaultPageSettings.Landscape = true;
            pd.PrintPage += (_, ev) =>
            {
                if (ev.Graphics == null) return;
                ev.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                ev.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                var sayfa = ev.MarginBounds;
                float oran = Math.Min((float)sayfa.Width / _biletGorseli.Width, (float)sayfa.Height / _biletGorseli.Height);
                int cizimW = (int)(_biletGorseli.Width * oran);
                int cizimH = (int)(_biletGorseli.Height * oran);
                int x = sayfa.Left + (sayfa.Width - cizimW) / 2;
                int y = sayfa.Top + (sayfa.Height - cizimH) / 2;

                ev.Graphics.DrawImage(_biletGorseli, new Rectangle(x, y, cizimW, cizimH));
            };

            using var dlg = new PrintDialog { Document = pd, UseEXDialog = true };
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                pd.Print();
                XtraMessageBox.Show("Bilet yazdırma / PDF çıktısı başarıyla gönderildi!", "Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Yazdırma sırasında hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnPngKaydet_Click(object? sender, EventArgs e)
    {
        using var sfd = new SaveFileDialog
        {
            Title = "VIP Bileti PNG Olarak Kaydet",
            Filter = "PNG Görseli (*.png)|*.png",
            FileName = $"VIP_Bilet_{_bilet.BiletKodu}.png"
        };

        if (sfd.ShowDialog(this) == DialogResult.OK)
        {
            _biletGorseli.Save(sfd.FileName, ImageFormat.Png);
            XtraMessageBox.Show($"VIP bilet görseli kaydedildi:\n{sfd.FileName}", "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _biletGorseli.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>
    /// Yüksek çözünürlüklü, filigransız, modern VIP Sinema / Tiyatro bilet görseli çizer.
    /// </summary>
    private static Bitmap YuksekCozunurlukluBiletCiz(Bilet bilet, int w, int h)
    {
        var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        bool tiyatroMu = bilet.Seans?.Etkinlik is TiyatroOyunu;
        Color vurgu = tiyatroMu ? Color.FromArgb(190, 18, 60) : Color.FromArgb(217, 119, 6);
        Color lacivert = Color.FromArgb(15, 23, 42);
        Color acikGri = Color.FromArgb(248, 250, 252);
        Color etiketGri = Color.FromArgb(100, 116, 139);

        // Arka plan & dış çerçeve
        g.Clear(acikGri);
        using (var disPen = new Pen(vurgu, 5F))
            g.DrawRectangle(disPen, 3, 3, w - 6, h - 6);

        // Üst Koyu Başlık Bandı
        using (var baslikBrush = new SolidBrush(lacivert))
            g.FillRectangle(baslikBrush, 5, 5, w - 10, 102);

        using (var cizgiBrush = new SolidBrush(vurgu))
            g.FillRectangle(cizgiBrush, 5, 104, w - 10, 6);

        using (var markaFont = new Font("Segoe UI", 22F, FontStyle.Bold))
        using (var altinBrush = new SolidBrush(Color.FromArgb(251, 191, 36)))
        {
            string baslik = tiyatroMu
                ? "CINE & STAGE PRO  |  VIP TİYATRO & SAHNE BİLETİ"
                : "CINE & STAGE PRO  |  VIP SİNEMA & IMAX BİLETİ";
            g.DrawString(baslik, markaFont, altinBrush, 36, 32);
        }

        using (var kodFont = new Font("Consolas", 17F, FontStyle.Bold))
        using (var beyazBrush = new SolidBrush(Color.White))
        {
            var sfSag = new StringFormat { Alignment = StringAlignment.Far };
            g.DrawString($"KOD: {bilet.BiletKodu}", kodFont, beyazBrush, new RectangleF(w - 300, 38, 265, 36), sfSag);
        }

        // Eser Başlığı & Tür
        string eserAdi = bilet.Seans?.Etkinlik?.Baslik ?? "Etkinlik";
        string kategori = bilet.Seans?.Etkinlik?.EtkinlikKategoriAdi ?? "Gösterim";
        string tur = bilet.Seans?.Etkinlik?.Tur ?? "-";
        int sure = bilet.Seans?.Etkinlik?.SureDakika ?? 120;

        using (var eserFont = new Font("Segoe UI", 28F, FontStyle.Bold))
        using (var lacivertBrush = new SolidBrush(lacivert))
            g.DrawString(eserAdi, eserFont, lacivertBrush, new RectangleF(36, 132, 760, 56));

        using (var altFont = new Font("Segoe UI", 14F, FontStyle.Italic))
        using (var griBrush = new SolidBrush(Color.FromArgb(71, 85, 105)))
            g.DrawString($"{kategori}  •  {tur}  •  {sure} dk", altFont, griBrush, 38, 192);

        // Sol Bilgi Alanları (2x3 Izgara)
        AlanCiz(g, 36, 255, "SALON / SAHNE", bilet.Seans?.Salon?.SalonAdi ?? "-", lacivert, etiketGri);
        AlanCiz(g, 420, 255, "TARİH VE SEANS", $"{bilet.Seans?.SeansTarihi:dd.MM.yyyy}  •  {bilet.Seans?.SeansSaati}", lacivert, etiketGri);

        AlanCiz(g, 36, 348, "İZLEYİCİ ADI SOYADI", bilet.Musteri?.AdSoyad ?? "-", lacivert, etiketGri);
        AlanCiz(g, 420, 348, "BİLET TÜRÜ", $"{bilet.BiletTipi} Bilet", lacivert, etiketGri);

        string kampanya = bilet.IndirimTutari > 0
            ? $"{bilet.UygulananKampanya} (-{bilet.IndirimTutari:C2})"
            : bilet.UygulananKampanya;
        AlanCiz(g, 36, 442, "UYGULANAN KAMPANYA (STRATEGY)", kampanya, lacivert, etiketGri);
        AlanCiz(g, 420, 442, "ÖDENEN TUTAR", $"{bilet.OdenenTutar:C2}", vurgu, etiketGri);

        // Sağ Koltuk No Rozeti
        var koltukKutu = new Rectangle(855, 138, 240, 118);
        using (var kBrush = new SolidBrush(vurgu))
            g.FillRectangle(kBrush, koltukKutu);

        var sfOrta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using (var kEtiketFont = new Font("Segoe UI", 12F, FontStyle.Bold))
        using (var kNoFont = new Font("Segoe UI", 36F, FontStyle.Bold))
        using (var beyaz = new SolidBrush(Color.White))
        {
            g.DrawString("KOLTUK NO", kEtiketFont, beyaz, new RectangleF(855, 148, 240, 28), sfOrta);
            g.DrawString(bilet.KoltukNo, kNoFont, beyaz, new RectangleF(855, 176, 240, 72), sfOrta);
        }

        // Sağ QR Matris Kodu (Deterministik bilet kodundan üretilen temiz QR desen)
        QrMatrisCiz(g, bilet.BiletKodu + bilet.KoltukNo, 875, 278, 200);

        using (var qrAltFont = new Font("Segoe UI", 11F, FontStyle.Bold))
        using (var griBrush = new SolidBrush(etiketGri))
            g.DrawString("Girişte Kodu Okutunuz", qrAltFont, griBrush, new RectangleF(855, 488, 240, 28), sfOrta);

        // Alt Dipnot Şeridi
        using (var ustPen = new Pen(Color.FromArgb(203, 213, 225), 1.5F))
            g.DrawLine(ustPen, 36, 548, w - 36, 548);

        using (var dipFont = new Font("Segoe UI", 12F, FontStyle.Regular))
        using (var griBrush = new SolidBrush(etiketGri))
        {
            string durum = bilet.IptalEdildiMi ? "İPTAL EDİLDİ" : "GEÇERLİ BİLET";
            g.DrawString($"Satış Tarihi: {bilet.SatisTarihi:dd.MM.yyyy HH:mm}   •   Durum: {durum}   •   İyi Seyirler Dileriz!", dipFont, griBrush, 36, 562);
        }

        return bmp;
    }

    private static void AlanCiz(Graphics g, float x, float y, string baslik, string deger, Color degerRenk, Color etiketRenk)
    {
        using var bFont = new Font("Segoe UI", 11F, FontStyle.Bold);
        using var dFont = new Font("Segoe UI", 15.5F, FontStyle.Bold);
        using var bBrush = new SolidBrush(etiketRenk);
        using var dBrush = new SolidBrush(degerRenk);

        g.DrawString(baslik, bFont, bBrush, x, y);
        g.DrawString(deger, dFont, dBrush, new RectangleF(x, y + 26, 365, 58));
    }

    private static void QrMatrisCiz(Graphics g, string veri, int x, int y, int boyut)
    {
        const int hucreSayisi = 21;
        int hucre = boyut / hucreSayisi;
        using var siyah = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var beyaz = new SolidBrush(Color.White);
        g.FillRectangle(beyaz, x - 6, y - 6, hucre * hucreSayisi + 12, hucre * hucreSayisi + 12);

        // 3 köşe konum işaretçisi (Finder patterns)
        void KoseCiz(int cx, int cy)
        {
            g.FillRectangle(siyah, x + cx * hucre, y + cy * hucre, 7 * hucre, 7 * hucre);
            g.FillRectangle(beyaz, x + (cx + 1) * hucre, y + (cy + 1) * hucre, 5 * hucre, 5 * hucre);
            g.FillRectangle(siyah, x + (cx + 2) * hucre, y + (cy + 2) * hucre, 3 * hucre, 3 * hucre);
        }

        KoseCiz(0, 0);
        KoseCiz(hucreSayisi - 7, 0);
        KoseCiz(0, hucreSayisi - 7);

        // Bilet koduna özgü deterministik veri modülleri
        int hash = veri.GetHashCode();
        var rnd = new Random(hash);
        for (int r = 0; r < hucreSayisi; r++)
        {
            for (int c = 0; c < hucreSayisi; c++)
            {
                bool koseIcinde =
                    (r < 8 && c < 8) ||
                    (r < 8 && c >= hucreSayisi - 8) ||
                    (r >= hucreSayisi - 8 && c < 8);
                if (koseIcinde) continue;

                if (rnd.Next(100) < 48)
                    g.FillRectangle(siyah, x + c * hucre, y + r * hucre, hucre, hucre);
            }
        }
    }
}
