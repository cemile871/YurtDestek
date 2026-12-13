using Microsoft.EntityFrameworkCore;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Core.Interfaces;
using YurtDestek.Data.Context;

namespace YurtDestek.API.Setup;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<YurtDestekDbContext>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        var sifreService = scope.ServiceProvider
            .GetRequiredService<ISifreService>();

        // Ariza kategorileri

        string[] kategoriler =
        {
            "Elektrik",
            "Su Tesisati",
            "Isitma",
            "Internet",
            "Mobilya",
            "Kapi ve Pencere",
            "Temizlik",
            "Aydinlatma",
            "Banyo ve Tuvalet",
            "Diger"
        };

        foreach (string kategori in kategoriler)
        {
            bool mevcut = await context.Kategoriler
                .AnyAsync(x => x.Ad == kategori);

            if (!mevcut)
            {
                context.Kategoriler.Add(new Kategori
                {
                    Ad = kategori,
                    AktifMi = true
                });
            }
        }

        await context.SaveChangesAsync();

        // Ilk yonetici hesabi

        bool yoneticiVar = await context.Kullanicilar
            .AnyAsync(x =>
                x.Rol == KullaniciRolu.Yonetici);

        if (!yoneticiVar)
        {
            string kullaniciAdi =
                configuration["Admin:KullaniciAdi"]
                ?? throw new InvalidOperationException(
                    "Yonetici kullanici adi bulunamadi.");

            string sifre =
                configuration["Admin:Sifre"]
                ?? throw new InvalidOperationException(
                    "Yonetici sifresi bulunamadi.");

            if (string.IsNullOrWhiteSpace(sifre) ||
                sifre.Length < 12 ||
                sifre.Length > 128)
            {
                throw new InvalidOperationException(
                    "Yonetici sifresi gecersiz.");
            }

            var kullanici = new Kullanici
            {
                KullaniciAdi = kullaniciAdi,
                SifreHash = sifreService.SifreHashle(sifre),
                Rol = KullaniciRolu.Yonetici,
                HesapEtkinMi = true,
                AktifMi = true
            };

            var yonetici = new Yonetici
            {
                Ad = configuration["Admin:Ad"] ?? "Yurt",
                Soyad = configuration["Admin:Soyad"]
                    ?? "Yoneticisi",

                Unvan = "Yurt Muduru",
                Kullanici = kullanici,
                AktifMi = true
            };

            context.Yoneticiler.Add(yonetici);

            await context.SaveChangesAsync();
        }
    }
}