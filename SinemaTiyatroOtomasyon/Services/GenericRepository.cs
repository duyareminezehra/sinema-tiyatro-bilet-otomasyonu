using Microsoft.EntityFrameworkCore;
using SinemaTiyatroOtomasyon.Data;
using SinemaTiyatroOtomasyon.Interfaces;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Services;

/// <summary>
/// Generic Repository sınıfı (OOP Generic yapılar, Kalıtım ve Arayüz uygulaması).
/// BaseEntity'den türeyen tüm tablolar için ortak CRUD işlemlerini sağlar.
/// </summary>
public class GenericRepository<T> : IRepository<T> where T : BaseEntity
{
    public virtual List<T> TumunuGetir()
    {
        using var db = new OtomasyonDbContext();
        return db.Set<T>().OrderByDescending(x => x.Id).ToList();
    }

    public virtual T? IdIleGetir(int id)
    {
        using var db = new OtomasyonDbContext();
        return db.Set<T>().Find(id);
    }

    public virtual void Ekle(T entity)
    {
        using var db = new OtomasyonDbContext();
        entity.OlusturulmaTarihi = DateTime.Now;
        db.Set<T>().Add(entity);
        db.SaveChanges();
    }

    public virtual void Guncelle(T entity)
    {
        using var db = new OtomasyonDbContext();
        db.Set<T>().Update(entity);
        db.SaveChanges();
    }

    public virtual void Sil(int id)
    {
        using var db = new OtomasyonDbContext();
        var kayit = db.Set<T>().Find(id)
            ?? throw new KeyNotFoundException($"Silinecek kayıt (#{id}) bulunamadı.");
        db.Set<T>().Remove(kayit);
        db.SaveChanges();
    }
}
