namespace SinemaTiyatroOtomasyon.Models;

/// <summary>
/// Bilet türlerini temsil eden enum yapısı.
/// </summary>
public enum BiletTipi
{
    Tam = 0,
    Ogrenci = 1,
    VIP = 2
}

/// <summary>
/// Tüm veritabanı varlıkları için soyut temel sınıf (Abstract Base Class).
/// Ortak özellikleri ve sanal (virtual) metotları barındırır.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
    public bool AktifMi { get; set; } = true;

    /// <summary>
    /// Alt sınıfların ezebileceği (override) sanal özet bilgi metodu.
    /// </summary>
    public virtual string OzetBilgiGetir()
    {
        return $"[#{Id}] Oluşturulma: {OlusturulmaTarihi:dd.MM.yyyy}";
    }
}
