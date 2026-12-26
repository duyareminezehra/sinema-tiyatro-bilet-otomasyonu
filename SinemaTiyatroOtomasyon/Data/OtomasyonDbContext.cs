using System.IO;
using Microsoft.EntityFrameworkCore;
using SinemaTiyatroOtomasyon.Models;

namespace SinemaTiyatroOtomasyon.Data;

/// <summary>
/// Entity Framework Core SQLite veritabanı bağlamı (DbContext).
/// OOP kalıtım hiyerarşisini (Etkinlik -> SinemaFilmi / TiyatroOyunu) ve
/// ilişkili tabloları (Salon, Seans, Musteri, Bilet) yönetir.
/// </summary>
public class OtomasyonDbContext : DbContext
{
    public DbSet<Etkinlik> Etkinlikler => Set<Etkinlik>();
    public DbSet<SinemaFilmi> SinemaFilmleri => Set<SinemaFilmi>();
    public DbSet<TiyatroOyunu> TiyatroOyunlari => Set<TiyatroOyunu>();
    public DbSet<Salon> Salonlar => Set<Salon>();
    public DbSet<Seans> Seanslar => Set<Seans>();
    public DbSet<Musteri> Musteriler => Set<Musteri>();
    public DbSet<Bilet> Biletler => Set<Bilet>();

    public static string VeritabaniDosyaYolu =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SinemaTiyatroOtomasyon.db");

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={VeritabaniDosyaYolu}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // OOP Kalıtım Haritalaması (TPH - Table Per Hierarchy)
        modelBuilder.Entity<Etkinlik>()
            .HasDiscriminator<string>("EtkinlikTipi")
            .HasValue<SinemaFilmi>("Sinema")
            .HasValue<TiyatroOyunu>("Tiyatro");

        // İlişkiler: Etkinlik (1) -> Seans (N)
        modelBuilder.Entity<Seans>()
            .HasOne(s => s.Etkinlik)
            .WithMany(e => e.Seanslar)
            .HasForeignKey(s => s.EtkinlikId)
            .OnDelete(DeleteBehavior.Cascade);

        // İlişkiler: Salon (1) -> Seans (N)
        modelBuilder.Entity<Seans>()
            .HasOne(s => s.Salon)
            .WithMany(sal => sal.Seanslar)
            .HasForeignKey(s => s.SalonId)
            .OnDelete(DeleteBehavior.Restrict);

        // İlişkiler: Seans (1) -> Bilet (N)
        modelBuilder.Entity<Bilet>()
            .HasOne(b => b.Seans)
            .WithMany(s => s.Biletler)
            .HasForeignKey(b => b.SeansId)
            .OnDelete(DeleteBehavior.Cascade);

        // İlişkiler: Musteri (1) -> Bilet (N)
        modelBuilder.Entity<Bilet>()
            .HasOne(b => b.Musteri)
            .WithMany(m => m.Biletler)
            .HasForeignKey(b => b.MusteriId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
