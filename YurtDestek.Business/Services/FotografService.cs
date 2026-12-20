using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class FotografService
{
    private readonly YurtDestekDbContext _context;

    public const long MaksimumBoyut = 5 * 1024 * 1024;
    public const int MaksimumFotograf = 3;

    private readonly string _klasor;

    public FotografService(YurtDestekDbContext context)
    {
        _context = context;

        _klasor = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "YurtDestek",
            "Fotograflar");

        Directory.CreateDirectory(_klasor);
    }

    private IQueryable<Ariza> ErisilebilirArizalar(
        int kullaniciId,
        bool yoneticiMi)
    {
        var sorgu = _context.Arizalar.AsQueryable();

        if (!yoneticiMi)
        {
            sorgu = sorgu.Where(x =>
                x.Ogrenci.KullaniciId == kullaniciId &&
                x.Ogrenci.AktifMi &&
                x.Ogrenci.Kullanici.AktifMi);
        }

        return sorgu;
    }

    private static string? FotografTurunuBelirle(
        byte[] veri)
    {
        // JPEG dosya imzasi
        if (veri.Length >= 3 &&
            veri[0] == 0xFF &&
            veri[1] == 0xD8 &&
            veri[2] == 0xFF)
        {
            return "image/jpeg";
        }

        // PNG dosya imzasi
        byte[] pngImzasi =
        {
            137, 80, 78, 71, 13, 10, 26, 10
        };

        if (veri.Length >= 8 &&
            veri.Take(8).SequenceEqual(pngImzasi))
        {
            return "image/png";
        }

        return null;
    }

    public async Task<FotografKayitSonucu> EkleAsync(
        int arizaId,
        int kullaniciId,
        string dosyaAdi,
        byte[] veri)
    {
        if (veri.Length == 0 ||
            veri.Length > MaksimumBoyut)
        {
            return new(false,
                "Fotograf boyutu en fazla 5 MB olabilir.");
        }

        string uzanti = Path.GetExtension(dosyaAdi)
            .ToLowerInvariant();

        string? dosyaTuru =
            FotografTurunuBelirle(veri);

        bool gecerli =
            (dosyaTuru == "image/jpeg" &&
                (uzanti == ".jpg" || uzanti == ".jpeg"))
            ||
            (dosyaTuru == "image/png" &&
                uzanti == ".png");

        if (!gecerli)
        {
            return new(false,
                "Yalnizca JPG, JPEG ve PNG kabul edilir.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ariza = await ErisilebilirArizalar(
                kullaniciId, false)
            .FirstOrDefaultAsync(x => x.Id == arizaId);

        if (ariza == null)
        {
            return new(false, "Ariza bulunamadi.");
        }

        if (ariza.Durum != ArizaDurumu.Bildirildi)
        {
            return new(false,
                "Incelenmeye baslanan arizaya fotograf eklenemez.");
        }

        int fotografSayisi =
            await _context.ArizaFotograflari
                .CountAsync(x => x.ArizaId == arizaId);

        if (fotografSayisi >= MaksimumFotograf)
        {
            return new(false,
                "Bir arizaya en fazla 3 fotograf eklenebilir.");
        }

        string guvenliDosyaAdi =
            Guid.NewGuid().ToString("N") + uzanti;

        string tamYol = Path.Combine(
            _klasor, guvenliDosyaAdi);

        var fotograf = new ArizaFotograf
        {
            ArizaId = arizaId,
            DosyaAdi = guvenliDosyaAdi,
            DosyaYolu = guvenliDosyaAdi,
            DosyaTuru = dosyaTuru!,
            DosyaBoyutu = veri.LongLength
        };

        try
        {
            await File.WriteAllBytesAsync(tamYol, veri);

            _context.ArizaFotograflari.Add(fotograf);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            if (File.Exists(tamYol))
            {
                File.Delete(tamYol);
            }

            throw;
        }

        return new(true,
            "Fotograf basariyla eklendi.",
            fotograf.Id);
    }

    public async Task<List<FotografListeModel>?>
        ListeleAsync(
            int arizaId,
            int kullaniciId,
            bool yoneticiMi)
    {
        bool erisimVar =
            await ErisilebilirArizalar(
                    kullaniciId, yoneticiMi)
                .AnyAsync(x => x.Id == arizaId);

        if (!erisimVar)
        {
            return null;
        }

        return await _context.ArizaFotograflari
            .AsNoTracking()
            .Where(x => x.ArizaId == arizaId)
            .OrderBy(x => x.OlusturmaTarihi)
            .Select(x => new FotografListeModel(
                x.Id,
                x.ArizaId,
                x.DosyaAdi,
                x.DosyaTuru,
                x.DosyaBoyutu,
                x.OlusturmaTarihi))
            .ToListAsync();
    }

    public async Task<(byte[] Veri, string Tur)?>
        FotografGetirAsync(
            int fotografId,
            int kullaniciId,
            bool yoneticiMi)
    {
        var arizalar = ErisilebilirArizalar(
            kullaniciId, yoneticiMi);

        var fotograf = await _context.ArizaFotograflari
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == fotografId &&
                arizalar.Any(a => a.Id == x.ArizaId));

        if (fotograf == null)
        {
            return null;
        }

        string tamYol = Path.Combine(
            _klasor,
            Path.GetFileName(fotograf.DosyaYolu));

        if (!File.Exists(tamYol))
        {
            return null;
        }

        byte[] veri =
            await File.ReadAllBytesAsync(tamYol);

        return (veri, fotograf.DosyaTuru);
    }

    public async Task<IslemSonucu> SilAsync(
        int fotografId,
        int kullaniciId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var fotograf = await _context.ArizaFotograflari
            .Include(x => x.Ariza)
            .FirstOrDefaultAsync(x =>
                x.Id == fotografId &&
                x.Ariza.Ogrenci.KullaniciId == kullaniciId &&
                x.Ariza.Ogrenci.AktifMi &&
                x.Ariza.Ogrenci.Kullanici.AktifMi);

        if (fotograf == null)
        {
            return new(false, "Fotograf bulunamadi.");
        }

        if (fotograf.Ariza.Durum !=
            ArizaDurumu.Bildirildi)
        {
            return new(false,
                "Incelenen arizanin fotografi silinemez.");
        }

        string tamYol = Path.Combine(
            _klasor,
            Path.GetFileName(fotograf.DosyaYolu));

        _context.ArizaFotograflari.Remove(fotograf);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        try
        {
            if (File.Exists(tamYol))
            {
                File.Delete(tamYol);
            }
        }
        catch (IOException)
        {
            return new(true,
                "Fotograf kaydi silindi. Dosya temizligi gerekli.");
        }
        catch (UnauthorizedAccessException)
        {
            return new(true,
                "Fotograf kaydi silindi. Dosya temizligi gerekli.");
        }

        return new(true, "Fotograf silindi.");
    }
}
