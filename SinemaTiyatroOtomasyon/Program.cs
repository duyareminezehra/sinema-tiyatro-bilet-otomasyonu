using SinemaTiyatroOtomasyon.Data;
using SinemaTiyatroOtomasyon.Forms;

namespace SinemaTiyatroOtomasyon;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            VeritabaniBaslatici.VeritabaniniHazirla();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Veritabanı başlatılırken bir hata oluştu:\n{ex.Message}",
                "Veritabanı Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        Application.Run(new AnaForm());
    }
}
