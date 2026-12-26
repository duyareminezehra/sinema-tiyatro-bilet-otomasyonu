using System.Drawing;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.BarCode;
using DevExpress.XtraReports.UI;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Reports;

/// <summary>
/// DevExpress Reporting (XtraReport) ile oluşturulan QR Kodlu VIP Sinema ve Tiyatro Bilet Çıktısı.
/// Önizleme penceresinden doğrudan PDF olarak dışa aktarılabilir veya yazdırılabilir.
/// </summary>
public class BiletXtraReport : XtraReport
{
    public BiletXtraReport(Bilet bilet)
    {
        PaperKind = DXPaperKind.A5;
        Landscape = true;
        Margins = new System.Drawing.Printing.Margins(30, 30, 82, 25);

        var detailBand = new DetailBand { HeightF = 415F };
        Bands.Add(detailBand);

        bool tiyatroMu = bilet.Seans?.Etkinlik is TiyatroOyunu;
        Color vurguRenk = tiyatroMu ? Color.FromArgb(190, 18, 60) : Color.FromArgb(217, 119, 6);
        Color koyuArkaPlan = Color.FromArgb(15, 23, 42);

        // Dış Bilet Çerçevesi
        var disPanel = new XRPanel
        {
            BoundsF = new RectangleF(0, 0, 760, 410),
            BackColor = Color.FromArgb(248, 250, 252),
            Borders = BorderSide.All,
            BorderColor = vurguRenk,
            BorderWidth = 2.5F
        };

        // Üst Başlık Şeridi
        var baslikPanel = new XRPanel
        {
            BoundsF = new RectangleF(0, 0, 760, 68),
            BackColor = koyuArkaPlan,
            Borders = BorderSide.Bottom,
            BorderColor = vurguRenk,
            BorderWidth = 4F
        };

        var lblMarka = new XRLabel
        {
            Text = tiyatroMu
                ? "CINE & STAGE PRO  |  VIP TİYATRO & SAHNE BİLETİ"
                : "CINE & STAGE PRO  |  VIP SİNEMA & IMAX BİLETİ",
            BoundsF = new RectangleF(24, 16, 540, 36),
            ForeColor = Color.FromArgb(251, 191, 36),
            Font = new DXFont("Segoe UI", 15F, DXFontStyle.Bold)
        };

        var lblKod = new XRLabel
        {
            Text = $"KOD: {bilet.BiletKodu}",
            BoundsF = new RectangleF(565, 18, 175, 32),
            ForeColor = Color.White,
            TextAlignment = TextAlignment.MiddleRight,
            Font = new DXFont("Consolas", 12F, DXFontStyle.Bold)
        };

        baslikPanel.Controls.Add(lblMarka);
        baslikPanel.Controls.Add(lblKod);
        disPanel.Controls.Add(baslikPanel);

        // Eser Başlığı
        string eserAdi = bilet.Seans?.Etkinlik?.Baslik ?? "Etkinlik";
        string kategori = bilet.Seans?.Etkinlik?.EtkinlikKategoriAdi ?? "Gösterim";
        string tur = bilet.Seans?.Etkinlik?.Tur ?? "-";

        var lblEser = new XRLabel
        {
            Text = eserAdi,
            BoundsF = new RectangleF(24, 84, 520, 40),
            ForeColor = koyuArkaPlan,
            Font = new DXFont("Segoe UI", 18F, DXFontStyle.Bold)
        };

        var lblAltBaslik = new XRLabel
        {
            Text = $"{kategori}  •  {tur}  •  {(bilet.Seans?.Etkinlik?.SureDakika ?? 120)} dk",
            BoundsF = new RectangleF(24, 124, 520, 24),
            ForeColor = Color.FromArgb(71, 85, 105),
            Font = new DXFont("Segoe UI", 10F, DXFontStyle.Italic)
        };

        disPanel.Controls.Add(lblEser);
        disPanel.Controls.Add(lblAltBaslik);

        // Detay Bilgi Alanları
        BilgiAlaniEkle(disPanel, 24, 168, "SALON / SAHNE", bilet.Seans?.Salon?.SalonAdi ?? "-");
        BilgiAlaniEkle(disPanel, 280, 168, "TARİH VE SEANS", $"{bilet.Seans?.SeansTarihi:dd.MM.yyyy}  •  {bilet.Seans?.SeansSaati}");
        BilgiAlaniEkle(disPanel, 24, 232, "İZLEYİCİ ADI SOYADI", bilet.Musteri?.AdSoyad ?? "-");
        BilgiAlaniEkle(disPanel, 280, 232, "BİLET TÜRÜ", $"{bilet.BiletTipi} Bilet");

        string kampanyaMetni = bilet.IndirimTutari > 0
            ? $"{bilet.UygulananKampanya} (-{bilet.IndirimTutari:C2})"
            : bilet.UygulananKampanya;
        BilgiAlaniEkle(disPanel, 24, 296, "UYGULANAN KAMPANYA (STRATEGY)", kampanyaMetni);
        BilgiAlaniEkle(disPanel, 280, 296, "ÖDENEN TUTAR", $"{bilet.OdenenTutar:C2}", vurguRenk);

        // Sağ Koltuk Rozeti
        var koltukPanel = new XRPanel
        {
            BoundsF = new RectangleF(575, 88, 160, 78),
            BackColor = vurguRenk,
            Borders = BorderSide.None
        };

        var lblKoltukEtiket = new XRLabel
        {
            Text = "KOLTUK NO",
            BoundsF = new RectangleF(0, 8, 160, 20),
            ForeColor = Color.White,
            TextAlignment = TextAlignment.MiddleCenter,
            Font = new DXFont("Segoe UI", 9F, DXFontStyle.Bold)
        };

        var lblKoltukNo = new XRLabel
        {
            Text = bilet.KoltukNo,
            BoundsF = new RectangleF(0, 28, 160, 44),
            ForeColor = Color.White,
            TextAlignment = TextAlignment.MiddleCenter,
            Font = new DXFont("Segoe UI", 24F, DXFontStyle.Bold)
        };

        koltukPanel.Controls.Add(lblKoltukEtiket);
        koltukPanel.Controls.Add(lblKoltukNo);
        disPanel.Controls.Add(koltukPanel);

        // Gerçek DevExpress QR Kod (XRBarCode)
        var qrKod = new XRBarCode
        {
            BoundsF = new RectangleF(585, 180, 140, 140),
            Symbology = new QRCodeGenerator
            {
                CompactionMode = QRCodeCompactionMode.Byte,
                ErrorCorrectionLevel = QRCodeErrorCorrectionLevel.M,
                Version = QRCodeVersion.AutoVersion
            },
            AutoModule = true,
            ShowText = false,
            Text = $"CINE-STAGE|{bilet.BiletKodu}|{eserAdi}|Koltuk:{bilet.KoltukNo}|{bilet.Seans?.SeansTarihi:yyyy-MM-dd} {bilet.Seans?.SeansSaati}|{bilet.OdenenTutar:F2}TL"
        };
        disPanel.Controls.Add(qrKod);

        var lblQrAlt = new XRLabel
        {
            Text = "Girişte QR Kodu Okutunuz",
            BoundsF = new RectangleF(570, 324, 170, 20),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlignment = TextAlignment.MiddleCenter,
            Font = new DXFont("Segoe UI", 8F, DXFontStyle.Bold)
        };
        disPanel.Controls.Add(lblQrAlt);

        // Alt Bilgi Şeridi
        var lblDipnot = new XRLabel
        {
            Text = $"Satış Tarihi: {bilet.SatisTarihi:dd.MM.yyyy HH:mm}  •  Durum: {(bilet.IptalEdildiMi ? "İPTAL EDİLDİ" : "GEÇERLİ BİLET")}  •  İyi Seyirler Dileriz!",
            BoundsF = new RectangleF(24, 370, 712, 24),
            ForeColor = Color.FromArgb(100, 116, 139),
            Borders = BorderSide.Top,
            BorderColor = Color.FromArgb(203, 213, 225),
            Font = new DXFont("Segoe UI", 8.5F, DXFontStyle.Regular),
            TextAlignment = TextAlignment.MiddleLeft
        };
        lblDipnot.Tag = "kenarlik";
        disPanel.Controls.Add(lblDipnot);

        // XtraReports'ta alt kontroller, ebeveyn panelin kenarlığını miras alır.
        // Etiket ve QR kod etrafındaki istenmeyen kırmızı çerçeveleri temizle.
        IcKenarliklariTemizle(disPanel);

        detailBand.Controls.Add(disPanel);
    }

    private static void IcKenarliklariTemizle(XRControl ebeveyn)
    {
        foreach (XRControl kontrol in ebeveyn.Controls)
        {
            if ((kontrol is XRLabel || kontrol is XRBarCode) && !Equals(kontrol.Tag, "kenarlik"))
                kontrol.Borders = BorderSide.None;

            if (kontrol.Controls.Count > 0)
                IcKenarliklariTemizle(kontrol);
        }
    }

    private static void BilgiAlaniEkle(XRPanel panel, float x, float y, string baslik, string deger, Color? degerRenk = null)
    {
        var lblBaslik = new XRLabel
        {
            Text = baslik,
            BoundsF = new RectangleF(x, y, 245, 18),
            ForeColor = Color.FromArgb(100, 116, 139),
            Font = new DXFont("Segoe UI", 8F, DXFontStyle.Bold)
        };

        var lblDeger = new XRLabel
        {
            Text = deger,
            BoundsF = new RectangleF(x, y + 18, 245, 26),
            ForeColor = degerRenk ?? Color.FromArgb(15, 23, 42),
            Font = new DXFont("Segoe UI", 11F, DXFontStyle.Bold)
        };

        panel.Controls.Add(lblBaslik);
        panel.Controls.Add(lblDeger);
    }
}
