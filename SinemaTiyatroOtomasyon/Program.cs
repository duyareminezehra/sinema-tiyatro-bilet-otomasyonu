using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.UserSkins;
using DevExpress.XtraEditors;
using SinemaTiyatroOtomasyon.Data;
using SinemaTiyatroOtomasyon.Forms;

namespace SinemaTiyatroOtomasyon;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // DevExpress Modern WXI Darkness (Yuvarlatılmış, Ferah Sinema Teması) & Yüksek DPI
        WindowsFormsSettings.SetDPIAware();
        BonusSkins.Register();
        SkinManager.EnableFormSkins();
        WindowsFormsSettings.DefaultFont = new System.Drawing.Font("Segoe UI", 9.75F);
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, "Darkness");

        try
        {
            VeritabaniBaslatici.VeritabaniniHazirla();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                $"Veritabanı başlatılırken bir hata oluştu:\n{ex.Message}",
                "Veritabanı Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        Application.Run(new AnaForm());
    }
}
