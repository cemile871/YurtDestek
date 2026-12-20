using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class OgrenciService
{
    private readonly YurtDestekDbContext _context;

    public OgrenciService(YurtDestekDbContext context)
    {
        _context = context;
    }

    public async Task<List<OgrenciListeModel>> ListeleAsync()
    {
        return await _context.Ogrenciler
            .AsNoTracking()
            .OrderBy(x => x.Ad)
            .ThenBy(x => x.Soyad)
            .Select(x => new OgrenciListeModel(
                x.Id,
                x.Ad,
                x.Soyad,
                x.OgrenciNumarasi,
                x.Telefon,
                x.OdaId,
                x.Oda.OdaNumarasi,
                x.Oda.Blok,
                x.AktifMi,
                x.Kullanici.HesapEtkinMi,
                x.YatakNumarasi))
            .ToListAsync();
    }

    public async Task<IslemSonucu> GuncelleAsync(
        int id,
        OgrenciGuncelleModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Ad) ||
            string.IsNullOrWhiteSpace(model.Soyad) ||
            model.Ad.Length > 100 ||
            model.Soyad.Length > 100)
        {
            return new(false,
                "Ad ve soyad bilgilerini kontrol ediniz.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ogrenci = await _context.Ogrenciler
            .FindAsync(id);

        if (ogrenci == null || !ogrenci.AktifMi)
        {
            return new(false,
                "Aktif ogrenci bulunamadi.");
        }

        var oda = await _context.Odalar
            .FirstOrDefaultAsync(x =>
                x.Id == model.OdaId && x.AktifMi);

        if (oda == null)
        {
            return new(false, "Oda bulunamadi.");
        }

        int kalanSayisi =
            await _context.Ogrenciler.CountAsync(x =>
                x.OdaId == oda.Id &&
                x.AktifMi &&
                x.Id != id);

        if (kalanSayisi >= oda.Kapasite)
        {
            return new(false, "Oda kapasitesi dolu.");
        }

        var yatak = model.YatakNumarasi
            ?? (ogrenci.OdaId == oda.Id ? ogrenci.YatakNumarasi : null);
        var yatakHatasi = await YatakAtamaService.KontrolAsync(_context, oda, yatak, ogrenci);
        if (yatakHatasi != null) return new(false, yatakHatasi);

        ogrenci.YatakNumarasi = yatak;
        ogrenci.Ad = model.Ad.Trim();
        ogrenci.Soyad = model.Soyad.Trim();
        ogrenci.OdaId = model.OdaId;
        ogrenci.GuncellemeTarihi = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            return new(false, "Yatak veya öğrenci kaydı değişmiş olabilir. Listeyi yenileyin.");
        }
        catch (System.Data.Common.DbException)
        {
            return new(false, "Yatak veya öğrenci kaydı değişmiş olabilir. Listeyi yenileyin.");
        }

        return new(true,
            "Ogrenci bilgileri guncellendi.");
    }

    public async Task<IslemSonucu> PasiflestirAsync(int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ogrenci = await _context.Ogrenciler
            .Include(x => x.Kullanici)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (ogrenci == null)
        {
            return new(false, "Ogrenci bulunamadi.");
        }

        if (!ogrenci.AktifMi)
        {
            return new(false, "Ogrenci zaten pasif.");
        }

        ogrenci.AktifMi = false;
        ogrenci.AyrilisTarihi = DateTime.UtcNow;
        ogrenci.GuncellemeTarihi = DateTime.UtcNow;

        ogrenci.Kullanici.AktifMi = false;
        ogrenci.Kullanici.HesapEtkinMi = false;
        ogrenci.Kullanici.SifreHash = null;
        ogrenci.Kullanici.GuncellemeTarihi = DateTime.UtcNow;

        var kodlar = await _context.DogrulamaKodlari
            .Where(x =>
                x.KullaniciId == ogrenci.KullaniciId &&
                !x.KullanildiMi &&
                !x.IptalEdildiMi)
            .ToListAsync();

        foreach (var kod in kodlar)
        {
            kod.IptalEdildiMi = true;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            "Ogrenci hesabi pasiflestirildi.");
    }
}
