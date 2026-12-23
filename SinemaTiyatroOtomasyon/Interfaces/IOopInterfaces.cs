using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Interfaces;

/// <summary>
/// Bilet fiyatlandırma davranışı için çok biçimli (polymorphic) arayüz.
/// </summary>
public interface IFiyatHesaplanabilir
{
    decimal FiyatHesapla(BiletTipi biletTipi);
    string FiyatAciklamasiGetir(BiletTipi biletTipi);
}

/// <summary>
/// Generic Repository arayüzü (OOP Generic yapılar ve Arayüz beklentisi için).
/// </summary>
/// <typeparam name="T">BaseEntity'den türeyen varlık tipi</typeparam>
public interface IRepository<T> where T : BaseEntity
{
    List<T> TumunuGetir();
    T? IdIleGetir(int id);
    void Ekle(T entity);
    void Guncelle(T entity);
    void Sil(int id);
}

/// <summary>
/// Yapay zeka destekli öneri ve analiz servisi sözleşmesi.
/// </summary>
public interface IYapayZekaAsistani
{
    Task<string> OneriUretAsync(string kullaniciTercihi, IEnumerable<Etkinlik> etkinlikler);
    string EtkinlikOzetVeAnalizOlustur(Etkinlik etkinlik, int satilanBiletSayisi, int toplamKapasite);
}

/// <summary>
/// İnternet üzerinden (Web API) canlı vizyon filmi ve katalog bilgisi çeken servis arayüzü.
/// </summary>
public interface IVizyonKatalogServisi
{
    Task<List<SinemaFilmi>> InternettenFilmAraAsync(string aramaTerimi);
}

/// <summary>
/// Strategy Tasarım Deseni (Design Pattern) için bilet indirim ve kampanya stratejisi arayüzü.
/// Açık/Kapalı İlkesi (Open-Closed Principle): Yeni bir kampanya eklemek için mevcut kodu değiştirmeden
/// bu arayüzü uygulayan yeni bir sınıf oluşturmak yeterlidir.
/// </summary>
public interface IIndirimStratejisi
{
    string KampanyaAdi { get; }
    string Aciklama { get; }
    bool UygulanabilirMi(Seans seans, Musteri? musteri, BiletTipi biletTipi);
    decimal IndirimliFiyatHesapla(decimal bazFiyat, Seans seans, Musteri? musteri, BiletTipi biletTipi);
}

