using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class ArizaService
{
    private readonly YurtDestekDbContext _context;

    public ArizaService(YurtDestekDbContext context)
    {
        _context = context;
    }

    private static bool GecerliMi(
        string baslik,
        string aciklama,
        Oncelik oncelik)
    {
        return
            !string.IsNullOrWhiteSpace(baslik) &&
            baslik.Trim().Length >= 3 &&
            baslik.Trim().Length <= 200 &&
            !string.IsNullOrWhiteSpace(aciklama) &&
            aciklama.Trim().Length >= 5 &&
            aciklama.Trim().Length <= 4000 &&
            Enum.IsDefined(oncelik);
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
                x.Ogrenci.AktifMi);
        }

        return sorgu;
    }

    private IQueryable<ArizaListeModel> ListeModelineDonustur(
        IQueryable<Ariza> sorgu)
    {
        return sorgu.Select(x => new ArizaListeModel(
            x.Id,
            x.Baslik,
            x.Aciklama,
            x.Ogrenci.Ad + " " + x.Ogrenci.Soyad,
            x.Oda.OdaNumarasi,
            x.Oda.Blok,
            x.KategoriId,
            x.Kategori.Ad,
            x.Durum,
            x.Oncelik,
            x.Personel == null
                ? null
                : x.Personel.Ad + " " + x.Personel.Soyad,
            x.OlusturmaTarihi,
            x.CozulmeTarihi,
            x.CozumAciklamasi));
    }

    public async Task<List<ArizaListeModel>> ListeleAsync(
        int kullaniciId,
        bool yoneticiMi)
    {
        var sorgu = ErisilebilirArizalar(
            kullaniciId, yoneticiMi)
            .AsNoTracking()
            .OrderByDescending(x => x.OlusturmaTarihi);

        return await ListeModelineDonustur(sorgu)
            .ToListAsync();
    }

    public async Task<ArizaListeModel?> DetayAsync(
        int id,
        int kullaniciId,
        bool yoneticiMi)
    {
        var sorgu = ErisilebilirArizalar(
            kullaniciId, yoneticiMi)
            .AsNoTracking()
            .Where(x => x.Id == id);

        return await ListeModelineDonustur(sorgu)
            .FirstOrDefaultAsync();
    }

    public async Task<ArizaKayitSonucu> EkleAsync(
        int kullaniciId,
        ArizaKayitModel model)
    {
        if (!GecerliMi(
            model.Baslik,
            model.Aciklama,
            model.Oncelik))
        {
            return new(false,
                "Ariza bilgilerini kontrol ediniz.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ogrenci = await _context.Ogrenciler
            .Include(x => x.Oda)
            .Include(x => x.Kullanici)
            .FirstOrDefaultAsync(x =>
                x.KullaniciId == kullaniciId &&
                x.AktifMi &&
                x.Kullanici.AktifMi &&
                x.Kullanici.HesapEtkinMi);

        if (ogrenci == null || !ogrenci.Oda.AktifMi)
        {
            return new(false,
                "Aktif ogrenci veya oda bulunamadi.");
        }

        bool kategoriVar =
            await _context.Kategoriler.AnyAsync(x =>
                x.Id == model.KategoriId &&
                x.AktifMi);

        if (!kategoriVar)
        {
            return new(false,
                "Gecersiz ariza kategorisi.");
        }
        var personel =
    await ArizaYonetimService.PersonelSecAsync(
        _context, model.KategoriId);

        var ariza = new Ariza
        {
            Baslik = model.Baslik.Trim(),
            Aciklama = model.Aciklama.Trim(),
            OgrenciId = ogrenci.Id,
            OdaId = ogrenci.OdaId,
            KategoriId = model.KategoriId,
            PersonelId = personel?.Id,
            Oncelik = model.Oncelik,
            Durum = ArizaDurumu.Bildirildi,
            OlusturmaTarihi = DateTime.UtcNow
        };

        ariza.IslemGecmisi.Add(new ArizaGecmisi
        {
            KullaniciId = kullaniciId,
            EskiDurum = null,
            YeniDurum = ArizaDurumu.Bildirildi,
            Aciklama = personel == null
    ? "Ariza bildirimi olusturuldu. Uygun personel bekleniyor."
    : $"Ariza bildirimi olusturuldu. Sistem tarafindan {personel.AdSoyad} gorevlendirildi."
        });

        _context.Arizalar.Add(ariza);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            "Ariza bildiriminiz basariyla olusturuldu.",
            ariza.Id);
    }

    public async Task<IslemSonucu> GuncelleAsync(
        int id,
        int kullaniciId,
        ArizaGuncelleModel model)
    {
        if (!GecerliMi(
            model.Baslik,
            model.Aciklama,
            model.Oncelik))
        {
            return new(false,
                "Ariza bilgilerini kontrol ediniz.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ariza = await ErisilebilirArizalar(
                kullaniciId, false)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (ariza == null)
        {
            return new(false,
                "Ariza bulunamadi.");
        }

        if (ariza.Durum != ArizaDurumu.Bildirildi)
        {
            return new(false,
                "Incelenmeye baslanan ariza duzenlenemez.");
        }

        bool kategoriVar =
            await _context.Kategoriler.AnyAsync(x =>
                x.Id == model.KategoriId &&
                x.AktifMi);

        if (!kategoriVar)
        {
            return new(false,
                "Gecersiz kategori.");
        }
        var personel =
    await ArizaYonetimService.PersonelSecAsync(
        _context,
        model.KategoriId,
        ariza.Id,
        ariza.PersonelId);

        ariza.PersonelId = personel?.Id;
        ariza.Baslik = model.Baslik.Trim();
        ariza.Aciklama = model.Aciklama.Trim();
        ariza.KategoriId = model.KategoriId;
        ariza.Oncelik = model.Oncelik;
        ariza.GuncellemeTarihi = DateTime.UtcNow;

        _context.ArizaGecmisleri.Add(
            new ArizaGecmisi
            {
                ArizaId = ariza.Id,
                KullaniciId = kullaniciId,
                EskiDurum = ariza.Durum,
                YeniDurum = ariza.Durum,
                Aciklama = "Ariza bilgileri guncellendi."
            });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            "Ariza bilgileri guncellendi.");
    }

    public async Task<IslemSonucu> SilAsync(
        int id,
        int kullaniciId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ariza = await ErisilebilirArizalar(
                kullaniciId, false)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (ariza == null)
        {
            return new(false,
                "Ariza bulunamadi.");
        }

        if (ariza.Durum != ArizaDurumu.Bildirildi)
        {
            return new(false,
                "Incelenen ariza silinemez.");
        }

        ariza.SilindiMi = true;
        ariza.Durum = ArizaDurumu.IptalEdildi;
        ariza.GuncellemeTarihi = DateTime.UtcNow;

        _context.ArizaGecmisleri.Add(
            new ArizaGecmisi
            {
                ArizaId = ariza.Id,
                KullaniciId = kullaniciId,
                EskiDurum = ArizaDurumu.Bildirildi,
                YeniDurum = ArizaDurumu.IptalEdildi,
                Aciklama = "Ogrenci bildirimi iptal etti."
            });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            "Ariza bildirimi silindi.");
    }
}