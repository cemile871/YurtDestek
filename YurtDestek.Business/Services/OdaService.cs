using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Core.Entities;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class OdaService
{
    private readonly YurtDestekDbContext _context;

    public OdaService(YurtDestekDbContext context)
    {
        _context = context;
    }

    public async Task<List<OdaListeModel>> ListeleAsync()
    {
        return await _context.Odalar
            .AsNoTracking()
            .OrderBy(x => x.Blok)
            .ThenBy(x => x.Kat)
            .ThenBy(x => x.OdaNumarasi)
            .Select(x => new OdaListeModel(
                x.Id,
                x.OdaNumarasi,
                x.Blok,
                x.Kat,
                x.Kapasite,
                x.Ogrenciler.Count(o => o.AktifMi),
                x.Kapasite -
                    x.Ogrenciler.Count(o => o.AktifMi),
                x.AktifMi,
                x.Ogrenciler.Where(o => o.AktifMi && o.YatakNumarasi.HasValue)
                    .Select(o => o.YatakNumarasi!.Value).OrderBy(n => n).ToList(),
                x.Ogrenciler.Count(o => o.AktifMi && o.YatakNumarasi == null)))
            .ToListAsync();
    }

    private static bool GecerliMi(OdaKayitModel model)
    {
        return
            !string.IsNullOrWhiteSpace(model.OdaNumarasi) &&
            model.OdaNumarasi.Trim().Length <= 20 &&
            !string.IsNullOrWhiteSpace(model.Blok) &&
            model.Blok.Trim().Length <= 50 &&
            model.Kapasite > 0 &&
            model.Kapasite <= 100;
    }

    public async Task<IslemSonucu> EkleAsync(
        OdaKayitModel model)
    {
        if (!GecerliMi(model))
        {
            return new(false,
                "Oda bilgilerini kontrol ediniz.");
        }

        string numara = model.OdaNumarasi.Trim();
        string blok = model.Blok.Trim().ToUpperInvariant();

        bool mevcut = await _context.Odalar.AnyAsync(x =>
            x.OdaNumarasi == numara &&
            x.Blok == blok);

        if (mevcut)
        {
            return new(false,
                "Bu blokta ayni numarali oda mevcut.");
        }

        var oda = new Oda
        {
            OdaNumarasi = numara,
            Blok = blok,
            Kat = model.Kat,
            Kapasite = model.Kapasite,
            AktifMi = true
        };

        _context.Odalar.Add(oda);

        await _context.SaveChangesAsync();

        return new(true, "Oda basariyla eklendi.");
    }

    public async Task<IslemSonucu> GuncelleAsync(
        int id,
        OdaKayitModel model)
    {
        if (!GecerliMi(model))
        {
            return new(false, "Gecersiz oda bilgileri.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var oda = await _context.Odalar.FindAsync(id);

        if (oda == null)
        {
            return new(false, "Oda bulunamadi.");
        }

        string numara = model.OdaNumarasi.Trim();
        string blok = model.Blok.Trim().ToUpperInvariant();

        bool mevcut = await _context.Odalar.AnyAsync(x =>
            x.Id != id &&
            x.OdaNumarasi == numara &&
            x.Blok == blok);

        if (mevcut)
        {
            return new(false,
                "Bu oda numarasi zaten kullaniliyor.");
        }

        int kalanSayisi =
            await _context.Ogrenciler.CountAsync(x =>
                x.OdaId == id && x.AktifMi);

        if (model.Kapasite < kalanSayisi)
        {
            return new(false,
                "Kapasite mevcut ogrenci sayisindan az olamaz.");
        }

        if (await _context.Ogrenciler.AnyAsync(x => x.OdaId == id &&
            x.AktifMi && x.YatakNumarasi > model.Kapasite))
            return new(false, "Yeni kapasite mevcut bir yatak numarasını dışarıda bırakıyor. Önce öğrenciyi başka yatağa alın.");

        oda.OdaNumarasi = numara;
        oda.Blok = blok;
        oda.Kat = model.Kat;
        oda.Kapasite = model.Kapasite;
        oda.GuncellemeTarihi = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true, "Oda bilgileri guncellendi.");
    }

    public async Task<IslemSonucu> PasiflestirAsync(int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var oda = await _context.Odalar.FindAsync(id);

        if (oda == null)
        {
            return new(false, "Oda bulunamadi.");
        }

        bool ogrenciVar =
            await _context.Ogrenciler.AnyAsync(x =>
                x.OdaId == id && x.AktifMi);

        if (ogrenciVar)
        {
            return new(false,
                "Odada aktif ogrenci bulunuyor.");
        }

        oda.AktifMi = false;
        oda.GuncellemeTarihi = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true, "Oda pasiflestirildi.");
    }

    public async Task<IslemSonucu> AktiflestirAsync(int id)
    {
        var oda = await _context.Odalar.FindAsync(id);

        if (oda == null)
        {
            return new(false, "Oda bulunamadi.");
        }

        oda.AktifMi = true;
        oda.GuncellemeTarihi = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new(true, "Oda aktiflestirildi.");
    }
}
