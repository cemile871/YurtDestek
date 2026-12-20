using Microsoft.EntityFrameworkCore;
using YurtDestek.Core.Entities;

namespace YurtDestek.Data.Context;

public class YurtDestekDbContext : DbContext
{
    public YurtDestekDbContext(
        DbContextOptions<YurtDestekDbContext> options)
        : base(options)
    {
    }

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Ogrenci> Ogrenciler => Set<Ogrenci>();
    public DbSet<Yonetici> Yoneticiler => Set<Yonetici>();
    public DbSet<Oda> Odalar => Set<Oda>();
    public DbSet<Personel> Personeller => Set<Personel>();
    public DbSet<Kategori> Kategoriler => Set<Kategori>();
    public DbSet<Ariza> Arizalar => Set<Ariza>();
    public DbSet<ArizaFotograf> ArizaFotograflari => Set<ArizaFotograf>();
    public DbSet<ArizaGecmisi> ArizaGecmisleri => Set<ArizaGecmisi>();
    public DbSet<Degerlendirme> Degerlendirmeler => Set<Degerlendirme>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
    public DbSet<DogrulamaKodu> DogrulamaKodlari => Set<DogrulamaKodu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Somut siniflari ayri tablolara esle
        modelBuilder.Ignore<BaseEntity>();
        modelBuilder.Ignore<Kisi>();

        // Kullanici
        modelBuilder.Entity<Kullanici>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.KullaniciAdi)
                .IsUnique();

            entity.Property(x => x.KullaniciAdi)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.SifreHash)
                .HasMaxLength(500);
        });

        // Oda
        modelBuilder.Entity<Oda>(entity =>
        {
            entity.HasIndex(x => new
            {
                x.Blok,
                x.OdaNumarasi
            }).IsUnique();

            entity.Property(x => x.OdaNumarasi)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(x => x.Blok)
                .HasMaxLength(50);

            entity.ToTable(t =>
                t.HasCheckConstraint(
                    "CK_Oda_Kapasite",
                    "\"Kapasite\" > 0"));
        });

        // Ogrenci
        modelBuilder.Entity<Ogrenci>(entity =>
        {
            entity.HasIndex(x => x.OgrenciNumarasi)
                .IsUnique();

            entity.HasIndex(x => x.OdaId);
            entity.HasIndex(x => new { x.OdaId, x.YatakNumarasi })
                .IsUnique()
                .HasFilter("\"AktifMi\" = TRUE AND \"YatakNumarasi\" IS NOT NULL");
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_Ogrenci_YatakNumarasi",
                "\"YatakNumarasi\" IS NULL OR \"YatakNumarasi\" > 0"));

            entity.Property(x => x.OgrenciNumarasi)
                .IsRequired()
                .HasMaxLength(30);

            entity.HasOne(x => x.Kullanici)
                .WithOne()
                .HasForeignKey<Ogrenci>(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Oda)
                .WithMany(x => x.Ogrenciler)
                .HasForeignKey(x => x.OdaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Yonetici
        modelBuilder.Entity<Yonetici>(entity =>
        {
            entity.HasOne(x => x.Kullanici)
                .WithOne()
                .HasForeignKey<Yonetici>(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.Unvan)
                .HasMaxLength(100);
        });

        // Kisi bilgileri
        modelBuilder.Entity<Ogrenci>().Ignore(x => x.AdSoyad);
        modelBuilder.Entity<Yonetici>().Ignore(x => x.AdSoyad);
        modelBuilder.Entity<Personel>().Ignore(x => x.AdSoyad);

        // Personel
        modelBuilder.Entity<Personel>(entity =>
        {
            entity.Property(x => x.UzmanlikAlani)
                .HasMaxLength(200);

            entity.HasMany(x => x.UzmanlikKategorileri)
                .WithMany(x => x.Personeller)
                .UsingEntity("PersonelKategorileri");
        });

        // Kategori
        modelBuilder.Entity<Kategori>(entity =>
        {
            entity.HasIndex(x => x.Ad)
                .IsUnique();

            entity.Property(x => x.Ad)
                .IsRequired()
                .HasMaxLength(100);
        });

        // Ariza
        modelBuilder.Entity<Ariza>(entity =>
        {
            entity.Property(x => x.Baslik)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.Aciklama)
                .IsRequired()
                .HasMaxLength(4000);

            entity.HasOne(x => x.Ogrenci)
                .WithMany(x => x.Arizalar)
                .HasForeignKey(x => x.OgrenciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Oda)
                .WithMany(x => x.Arizalar)
                .HasForeignKey(x => x.OdaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Kategori)
                .WithMany(x => x.Arizalar)
                .HasForeignKey(x => x.KategoriId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Personel)
                .WithMany(x => x.Arizalar)
                .HasForeignKey(x => x.PersonelId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne<Kategori>()
                .WithMany()
                .HasForeignKey(x => x.YapayZekaKategoriId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.Durum);
            entity.HasIndex(x => x.Oncelik);
            entity.HasIndex(x => x.OgrenciId);
            entity.HasIndex(x => x.OlusturmaTarihi);

            entity.HasQueryFilter(x => !x.SilindiMi);
        });

        // Ariza fotografi
        modelBuilder.Entity<ArizaFotograf>(entity =>
        {
            entity.HasOne(x => x.Ariza)
                .WithMany(x => x.Fotograflar)
                .HasForeignKey(x => x.ArizaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(x => !x.Ariza.SilindiMi);
        });

        // Ariza gecmisi
        modelBuilder.Entity<ArizaGecmisi>(entity =>
        {
            entity.HasOne(x => x.Ariza)
                .WithMany(x => x.IslemGecmisi)
                .HasForeignKey(x => x.ArizaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Kullanici)
                .WithMany()
                .HasForeignKey(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(x => !x.Ariza.SilindiMi);
        });

        // Degerlendirme
        modelBuilder.Entity<Degerlendirme>(entity =>
        {
            entity.HasOne(x => x.Ariza)
                .WithOne(x => x.Degerlendirme)
                .HasForeignKey<Degerlendirme>(x => x.ArizaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Ogrenci)
                .WithMany()
                .HasForeignKey(x => x.OgrenciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
                t.HasCheckConstraint(
                    "CK_Degerlendirme_Puan",
                    "\"Puan\" BETWEEN 1 AND 5"));

            entity.HasQueryFilter(x => !x.Ariza.SilindiMi);
        });

        // Bildirim
        modelBuilder.Entity<Bildirim>(entity =>
        {
            entity.HasOne(x => x.Kullanici)
                .WithMany()
                .HasForeignKey(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Ariza)
                .WithMany()
                .HasForeignKey(x => x.ArizaId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(x => new
            {
                x.KullaniciId,
                x.OkunduMu
            });
        });

        // SMS dogrulama kodu
        modelBuilder.Entity<DogrulamaKodu>(entity =>
        {
            entity.HasOne(x => x.Kullanici)
                .WithMany()
                .HasForeignKey(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(x => x.KodHash)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(x => x.Telefon)
                .HasMaxLength(30);

            entity.Ignore(x => x.GecerliMi);

            entity.HasIndex(x => new
            {
                x.KullaniciId,
                x.Amac
            });
        });
    }
}
