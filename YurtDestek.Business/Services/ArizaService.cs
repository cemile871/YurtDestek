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

    public async Task<ArizaSayfaModel> SayfalaAsync(int kullaniciId, bool yoneticiMi,
        int sayfa, int durum, int oncelik, int siralama, string? kategori,
        string? blok, string? personel, string? arama, CancellationToken ct, int sayfaBoyutu = 50, int? odaId = null, int? ogrenciId = null)
    {
        int boyut = RaporKurallari.SayfaBoyutu(sayfaBoyutu);
        var tum = ErisilebilirArizalar(kullaniciId, yoneticiMi).AsNoTracking();
        if (odaId.HasValue || ogrenciId.HasValue)
        {
            if (!yoneticiMi) throw new UnauthorizedAccessException();
            if (odaId.HasValue) tum = tum.Where(x => x.OdaId == odaId.Value);
            if (ogrenciId.HasValue) tum = tum.Where(x => x.OgrenciId == ogrenciId.Value);
        }
        var acik = tum.Where(x => x.Durum == ArizaDurumu.Bildirildi ||
            x.Durum == ArizaDurumu.Inceleniyor || x.Durum == ArizaDurumu.PersonelAtandi ||
            x.Durum == ArizaDurumu.Islemde || x.Durum == ArizaDurumu.TekrarAcildi);
        var cozulmus = tum.Where(x => x.Durum == ArizaDurumu.Cozuldu || x.Durum == ArizaDurumu.Kapatildi);
        var acil = acik.Where(x => x.Oncelik == Oncelik.Acil);
        var esik = DateTime.UtcNow.AddHours(-48);
        var gecikmis = acik.Where(x => x.OlusturmaTarihi < esik);
        var bugun = RaporKurallari.TurkiyeGunBaslangici(DateTime.UtcNow);
        var yarin = bugun.AddDays(1);
        var q = durum switch
        {
            1 => acik, 2 => tum.Where(x => x.Durum == ArizaDurumu.Islemde),
            3 => cozulmus, 4 => acil, 5 => gecikmis,
            6 => tum.Where(x => x.Durum == ArizaDurumu.IptalEdildi),
            7 => acik.Where(x => x.PersonelId == null),
            8 => tum.Where(x => x.OlusturmaTarihi >= bugun && x.OlusturmaTarihi < yarin),
            9 => tum.Where(x => x.CozulmeTarihi >= bugun && x.CozulmeTarihi < yarin),
            10 => tum.Where(x => x.Durum == ArizaDurumu.TekrarAcildi), _ => tum
        };
        if (oncelik >= 1 && oncelik <= 4)
        {
            var sec = oncelik switch { 1 => Oncelik.Dusuk, 2 => Oncelik.Normal,
                3 => Oncelik.Yuksek, _ => Oncelik.Acil };
            q = q.Where(x => x.Oncelik == sec);
        }
        if (!string.IsNullOrWhiteSpace(kategori)) q = q.Where(x => x.Kategori.Ad == kategori);
        if (yoneticiMi && !string.IsNullOrWhiteSpace(blok)) q = q.Where(x => x.Oda.Blok == blok);
        if (yoneticiMi && !string.IsNullOrWhiteSpace(personel))
            q = q.Where(x => (x.Personel == null ? "Atanmadı" : x.Personel.Ad + " " + x.Personel.Soyad) == personel);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim().ToLower();
            bool sayiMi = int.TryParse(metin, out int no);
            q = q.Where(x => (sayiMi && x.Id == no) ||
                x.Baslik.ToLower().Contains(metin) || x.Kategori.Ad.ToLower().Contains(metin) ||
                (yoneticiMi && ((x.Ogrenci.Ad + " " + x.Ogrenci.Soyad).ToLower().Contains(metin) ||
                (x.Oda.Blok + "-" + x.Oda.OdaNumarasi).ToLower().Contains(metin))));
        }
        int filtreli = await q.CountAsync(ct);
        sayfa = RaporKurallari.Sayfa(sayfa, filtreli, boyut);
        var sirali = siralama switch {
            1 => q.OrderByDescending(x => x.Id),
            2 => q.OrderByDescending(x => x.OlusturmaTarihi).ThenByDescending(x => x.Id),
            3 => q.OrderBy(x => x.OlusturmaTarihi).ThenBy(x => x.Id),
            _ => q.OrderBy(x => x.Id) };
        var kayitlar = await ListeModelineDonustur(sirali.Skip(sayfa*boyut).Take(boyut)).ToListAsync(ct);
        return new ArizaSayfaModel(kayitlar, await tum.CountAsync(ct), await acik.CountAsync(ct),
            await cozulmus.CountAsync(ct), await acil.CountAsync(ct), await gecikmis.CountAsync(ct), filtreli, sayfa,
            await tum.Select(x => x.Kategori.Ad).Distinct().OrderBy(x => x).ToListAsync(ct),
            yoneticiMi ? await tum.Select(x => x.Oda.Blok).Distinct().OrderBy(x => x).ToListAsync(ct) : new List<string>(),
            yoneticiMi ? await tum.Select(x => x.Personel == null ? "Atanmadı" : x.Personel.Ad + " " + x.Personel.Soyad).Distinct().OrderBy(x => x).ToListAsync(ct) : new List<string>());
    }

    public async Task<OperasyonOzet> OperasyonAsync(CancellationToken ct)
    {
        var tum = _context.Arizalar.AsNoTracking();
        var acik = tum.Where(x => x.Durum != ArizaDurumu.Cozuldu &&
            x.Durum != ArizaDurumu.Kapatildi && x.Durum != ArizaDurumu.IptalEdildi);
        var now = DateTime.UtcNow;
        var bugun = RaporKurallari.TurkiyeGunBaslangici(now);
        var yarin = bugun.AddDays(1);
        var ilk = bugun.AddDays(-29);
        var gecikmis = acik.Where(x => x.OlusturmaTarihi < now.AddHours(-48));
        var acil = acik.Where(x => x.Oncelik == Oncelik.Acil);
        // Only grouped counts cross the database boundary; never download all fault rows.
        var yeni = await tum.Where(x => x.OlusturmaTarihi >= ilk && x.OlusturmaTarihi < yarin)
            .GroupBy(x => x.OlusturmaTarihi.AddHours(3).Date)
            .Select(g => new { Gun = g.Key, Sayi = g.Count() }).ToListAsync(ct);
        var cozulmus = await tum.Where(x => x.CozulmeTarihi.HasValue &&
            x.CozulmeTarihi.Value >= ilk && x.CozulmeTarihi.Value < yarin)
            .GroupBy(x => x.CozulmeTarihi!.Value.AddHours(3).Date)
            .Select(g => new { Gun = g.Key, Sayi = g.Count() }).ToListAsync(ct);
        var gunler = Enumerable.Range(0,30).Select(i => {
            var gun = ilk.AddDays(i).AddHours(3).Date;
            return new GunOzet(gun.ToString("dd.MM"),
                yeni.FirstOrDefault(x => x.Gun == gun)?.Sayi ?? 0,
                cozulmus.FirstOrDefault(x => x.Gun == gun)?.Sayi ?? 0);
        }).ToList();
        var blok = await acik.GroupBy(x => x.Oda.Blok).Select(g => new { Ad = g.Key, Sayi = g.Count() })
            .OrderByDescending(x => x.Sayi).Take(8).ToListAsync(ct);
        var kategori = await acik.GroupBy(x => x.Kategori.Ad).Select(g => new { Ad = g.Key, Sayi = g.Count() })
            .OrderByDescending(x => x.Sayi).Take(8).ToListAsync(ct);
        var personel = await acik.GroupBy(x => x.Personel == null ? "Atanmadı" : x.Personel.Ad + " " + x.Personel.Soyad)
            .Select(g => new { Ad = g.Key, Sayi = g.Count() }).OrderByDescending(x => x.Sayi).Take(8).ToListAsync(ct);
        var kritik = await ListeModelineDonustur(acik.Where(x => x.Oncelik == Oncelik.Acil || x.OlusturmaTarihi < now.AddHours(-48))
            .OrderByDescending(x => x.Oncelik).ThenBy(x => x.OlusturmaTarihi).Take(6)).ToListAsync(ct);
        var son = await ListeModelineDonustur(tum.OrderByDescending(x => x.OlusturmaTarihi).ThenByDescending(x => x.Id).Take(6)).ToListAsync(ct);
        var tekrar = await ListeModelineDonustur(tum.Where(x => x.Durum == ArizaDurumu.TekrarAcildi)
            .OrderByDescending(x => x.GuncellemeTarihi).Take(6)).ToListAsync(ct);
        return new OperasyonOzet(await acik.CountAsync(ct), gunler[^1].Yeni, await acil.CountAsync(ct),
            await acik.CountAsync(x => x.PersonelId == null,ct), await acik.CountAsync(x => x.Durum == ArizaDurumu.Islemde,ct),
            await gecikmis.CountAsync(ct), gunler[^1].Cozulen, gunler,blok.Select(x => new OzetGrup(x.Ad,x.Sayi)).ToList(),kategori.Select(x => new OzetGrup(x.Ad,x.Sayi)).ToList(),personel.Select(x => new OzetGrup(x.Ad,x.Sayi)).ToList(),kritik,son,tekrar);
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
