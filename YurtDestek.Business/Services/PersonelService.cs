using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class PersonelService
{
    private readonly YurtDestekDbContext _context;

    public PersonelService(YurtDestekDbContext context)
    {
        _context = context;
    }

    public async Task<List<PersonelListeModel>> ListeleAsync()
    {
        return await _context.Personeller
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.Soyad)
            .Select(x => new PersonelListeModel(
                x.Id,
                x.Ad,
                x.Soyad,
                x.Telefon,
                x.UzmanlikAlani,
                x.MusaitMi,
                x.AktifMi,

                x.UzmanlikKategorileri
                    .Select(k => k.Id)
                    .ToList(),

                x.UzmanlikKategorileri
                    .Select(k => k.Ad)
                    .ToList(),

                x.Arizalar.Count(a =>
                    a.Durum != ArizaDurumu.Cozuldu &&
                    a.Durum != ArizaDurumu.Kapatildi &&
                    a.Durum != ArizaDurumu.IptalEdildi)))
            .ToListAsync();
    }

    private static bool GecerliMi(
        PersonelKayitModel model)
    {
        return
            !string.IsNullOrWhiteSpace(model.Ad) &&
            model.Ad.Length <= 100 &&
            !string.IsNullOrWhiteSpace(model.Soyad) &&
            model.Soyad.Length <= 100 &&
            !string.IsNullOrWhiteSpace(model.Telefon) &&
            model.Telefon.Length <= 30 &&
            !string.IsNullOrWhiteSpace(model.UzmanlikAlani) &&
            model.UzmanlikAlani.Length <= 200 &&
            model.KategoriIdleri != null &&
            model.KategoriIdleri.Count > 0;
    }

    public async Task<IslemSonucu> EkleAsync(
        PersonelKayitModel model)
    {
        if (!GecerliMi(model))
        {
            return new(false,
                "Personel bilgilerini kontrol ediniz.");
        }

        var kategoriIdleri = model.KategoriIdleri
            .Distinct()
            .ToList();

        var kategoriler = await _context.Kategoriler
            .Where(x =>
                kategoriIdleri.Contains(x.Id) &&
                x.AktifMi)
            .ToListAsync();

        if (kategoriler.Count != kategoriIdleri.Count)
        {
            return new(false,
                "Gecersiz kategori secimi.");
        }

        var personel = new Personel
        {
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim(),
            Telefon = model.Telefon.Trim(),
            UzmanlikAlani = model.UzmanlikAlani.Trim(),
            MusaitMi = model.MusaitMi,
            AktifMi = true,
            UzmanlikKategorileri = kategoriler
        };

        _context.Personeller.Add(personel);

        await _context.SaveChangesAsync();

        return new(true,
            "Personel basariyla eklendi.");
    }

    public async Task<IslemSonucu> GuncelleAsync(
        int id,
        PersonelKayitModel model)
    {
        if (!GecerliMi(model))
        {
            return new(false,
                "Personel bilgilerini kontrol ediniz.");
        }

        var personel = await _context.Personeller
            .Include(x => x.UzmanlikKategorileri)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (personel == null || !personel.AktifMi)
        {
            return new(false,
                "Aktif personel bulunamadi.");
        }

        var kategoriIdleri = model.KategoriIdleri
            .Distinct()
            .ToList();

        var kategoriler = await _context.Kategoriler
            .Where(x =>
                kategoriIdleri.Contains(x.Id) &&
                x.AktifMi)
            .ToListAsync();

        if (kategoriler.Count != kategoriIdleri.Count)
        {
            return new(false,
                "Gecersiz kategori secimi.");
        }

        personel.Ad = model.Ad.Trim();
        personel.Soyad = model.Soyad.Trim();
        personel.Telefon = model.Telefon.Trim();

        personel.UzmanlikAlani =
            model.UzmanlikAlani.Trim();

        personel.MusaitMi = model.MusaitMi;

        personel.UzmanlikKategorileri.Clear();

        foreach (var kategori in kategoriler)
        {
            personel.UzmanlikKategorileri.Add(kategori);
        }

        personel.GuncellemeTarihi =
            DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new(true,
            "Personel bilgileri guncellendi.");
    }

    public async Task<IslemSonucu> MusaitlikDegistirAsync(
        int id,
        bool musaitMi)
    {
        var personel = await _context.Personeller
            .FindAsync(id);

        if (personel == null || !personel.AktifMi)
        {
            return new(false,
                "Aktif personel bulunamadi.");
        }

        personel.MusaitMi = musaitMi;

        personel.GuncellemeTarihi =
            DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new(true,
            "Musaitlik durumu guncellendi.");
    }

    public async Task<IslemSonucu> PasiflestirAsync(
        int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var personel = await _context.Personeller
            .FindAsync(id);

        if (personel == null)
        {
            return new(false,
                "Personel bulunamadi.");
        }

        bool aktifGoreviVar =
            await _context.Arizalar.AnyAsync(x =>
                x.PersonelId == id &&
                x.Durum != ArizaDurumu.Cozuldu &&
                x.Durum != ArizaDurumu.Kapatildi &&
                x.Durum != ArizaDurumu.IptalEdildi);

        if (aktifGoreviVar)
        {
            return new(false,
                "Personelin devam eden gorevleri var.");
        }

        personel.AktifMi = false;
        personel.MusaitMi = false;

        personel.GuncellemeTarihi =
            DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            "Personel pasiflestirildi.");
    }

    public async Task<IslemSonucu> AktiflestirAsync(
        int id)
    {
        var personel = await _context.Personeller
            .FindAsync(id);

        if (personel == null)
        {
            return new(false,
                "Personel bulunamadi.");
        }

        personel.AktifMi = true;
        personel.MusaitMi = true;

        personel.GuncellemeTarihi =
            DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new(true,
            "Personel aktiflestirildi.");
    }

    public async Task<List<KategoriListeModel>>
        KategorileriGetirAsync()
    {
        return await _context.Kategoriler
            .AsNoTracking()
            .Where(x => x.AktifMi)
            .OrderBy(x => x.Ad)
            .Select(x => new KategoriListeModel(
                x.Id,
                x.Ad,
                x.Aciklama))
            .ToListAsync();
    }
}