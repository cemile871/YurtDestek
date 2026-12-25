using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class ArizaYonetimService
{
    private readonly YurtDestekDbContext _context;

    public ArizaYonetimService(
        YurtDestekDbContext context)
    {
        _context = context;
    }

    // Arizaya uygun personelleri oner

    public async Task<List<PersonelOneriModel>>
    PersonelOnerAsync(int arizaId)
    {
        var ariza = await _context.Arizalar
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == arizaId);

        if (ariza == null)
            return new();

        return await UygunPersonellerAsync(
            _context, ariza.KategoriId, ariza.Id);
    }

    internal static async Task<List<PersonelOneriModel>>
        UygunPersonellerAsync(
            YurtDestekDbContext context,
            int kategoriId,
            int? haricArizaId = null)
    {
        var personeller = await context.Personeller
            .AsNoTracking()
            .Where(x =>
                x.AktifMi &&
                x.MusaitMi &&
                x.UzmanlikKategorileri.Any(k =>
                    k.Id == kategoriId))
            .Select(x => new PersonelOneriModel(
                x.Id,
                x.Ad + " " + x.Soyad,
                x.UzmanlikAlani,
                x.Arizalar.Count(a =>
                    a.Id != haricArizaId &&
                    a.Durum != ArizaDurumu.Cozuldu &&
                    a.Durum != ArizaDurumu.Kapatildi &&
                    a.Durum != ArizaDurumu.IptalEdildi)))
            .ToListAsync();

        return personeller
            .OrderBy(x => x.AktifGorevSayisi)
            .ThenBy(x => x.Id)
            .ToList();
    }

    internal static async Task<PersonelOneriModel?>
        PersonelSecAsync(
            YurtDestekDbContext context,
            int kategoriId,
            int? haricArizaId = null,
            int? tercihId = null)
    {
        var personeller = await UygunPersonellerAsync(
            context, kategoriId, haricArizaId);

        return personeller.FirstOrDefault(x =>
            x.Id == tercihId)
            ?? personeller.FirstOrDefault();
    }

    // Personel atama
    public async Task<IslemSonucu> PersonelAtaAsync(
        int arizaId,
        int yoneticiId,
        PersonelAtamaModel model)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ariza = await _context.Arizalar
            .Include(x => x.Ogrenci)
            .FirstOrDefaultAsync(x => x.Id == arizaId);

        if (ariza == null)
        {
            return new(false, "Ariza bulunamadi.");
        }

        if (ariza.Durum == ArizaDurumu.Cozuldu ||
            ariza.Durum == ArizaDurumu.Kapatildi ||
            ariza.Durum == ArizaDurumu.IptalEdildi)
        {
            return new(false,
                "Bu arizaya personel atanamaz.");
        }

        var personel = await _context.Personeller
            .Include(x => x.UzmanlikKategorileri)
            .FirstOrDefaultAsync(x =>
                x.Id == model.PersonelId &&
                x.AktifMi &&
                x.MusaitMi);

        if (personel == null)
        {
            return new(false,
                "Musait personel bulunamadi.");
        }

        if (!personel.UzmanlikKategorileri
            .Any(x => x.Id == ariza.KategoriId))
        {
            return new(false,
                "Personelin uzmanligi arizaya uygun degil.");
        }

        var eskiDurum = ariza.Durum;

        ariza.PersonelId = personel.Id;
        ariza.Durum = ArizaDurumu.PersonelAtandi;
        ariza.GuncellemeTarihi = DateTime.UtcNow;

        string mesaj =
            $"{personel.AdSoyad} isimli personel atandi.";

        GecmisEkle(
            ariza,
            yoneticiId,
            eskiDurum,
            mesaj);

        BildirimEkle(
            ariza,
            "Personel atandi",
            "Arizaniz icin teknik personel gorevlendirildi.",
            BildirimTuru.DurumDegisikligi);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true, "Personel basariyla atandi.");
    }

    // Ariza durumunu degistir

    public async Task<IslemSonucu> DurumDegistirAsync(
    int arizaId,
    int yoneticiId,
    ArizaDurumModel model,int? teknikId=null)
    {
        string aciklama = model.Aciklama?.Trim() ?? "";

        if (!Enum.IsDefined(model.Durum) ||
            aciklama.Length > 4000)
        {
            return new(false,
                "Durum ve aciklamayi kontrol ediniz.");
        }

        if (string.IsNullOrWhiteSpace(aciklama))
        {
            aciklama = model.Durum switch
            {
                ArizaDurumu.Inceleniyor =>
                    "Ariza incelemeye alindi.",

                ArizaDurumu.Islemde =>
                    "Ariza icin isleme baslandi.",

                ArizaDurumu.Cozuldu =>
                    "Ariza giderildi.",

                _ => DurumMetni(model.Durum)
            };
        }


        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ariza = await _context.Arizalar
            .Include(x => x.Ogrenci)
            .FirstOrDefaultAsync(x => x.Id == arizaId);

        if (ariza == null)
            return new(false, "Ariza bulunamadi.");

        bool ustlen=false;
        if(teknikId.HasValue)
        {
            int pid=teknikId.Value;
            var p=await _context.Personeller.Include(x=>x.UzmanlikKategorileri).FirstOrDefaultAsync(x=>x.Id==pid && x.AktifMi);
            if(p==null)return new(false,"Personel etkin değil.");
            ustlen=model.Durum==ArizaDurumu.PersonelAtandi && ariza.PersonelId==null &&
                   ariza.Durum==ArizaDurumu.Inceleniyor && p.MusaitMi && p.UzmanlikKategorileri.Any(k=>k.Id==ariza.KategoriId);
            if(ustlen) ariza.PersonelId=pid;
            else if(ariza.PersonelId!=pid || model.Durum is not (ArizaDurumu.Islemde or ArizaDurumu.Cozuldu))
                return new(false,"Görev değişmiş. Listeyi kontrol edin.");
        }
        if (!ustlen && !GecisGecerliMi(ariza.Durum, model.Durum))
        {
            return new(false,
                "Bu durum degisikligine izin verilmiyor.");
        }

        if ((model.Durum == ArizaDurumu.Islemde ||
             model.Durum == ArizaDurumu.Cozuldu) &&
            ariza.PersonelId == null)
        {
            return new(false,
                "Once teknik personel atayiniz.");
        }

        if (model.Durum == ArizaDurumu.Islemde)
        {
            bool personelAktif =
                await _context.Personeller.AnyAsync(x =>
                    x.Id == ariza.PersonelId &&
                    x.AktifMi);

            if (!personelAktif)
            {
                return new(false,
                    "Atanan personel artik aktif degil.");
            }
        }

        var eskiDurum = ariza.Durum;

        ariza.Durum = model.Durum;
        ariza.GuncellemeTarihi = DateTime.UtcNow;

        if (model.Durum == ArizaDurumu.Cozuldu)
        {
            ariza.CozulmeTarihi = DateTime.UtcNow;
            ariza.CozumAciklamasi = aciklama;
        }

        GecmisEkle(
            ariza,
            yoneticiId,
            eskiDurum,
            aciklama);

        if (model.Durum == ArizaDurumu.Inceleniyor)
        {
            var personel = await PersonelSecAsync(
                _context,
                ariza.KategoriId,
                ariza.Id,
                ariza.PersonelId);

            ariza.PersonelId = personel?.Id;

            if (personel != null)
            {
                ariza.Durum = ArizaDurumu.PersonelAtandi;

                GecmisEkle(
                    ariza,
                    yoneticiId,
                    ArizaDurumu.Inceleniyor,
                    $"Sistem tarafindan {personel.AdSoyad} otomatik atandi.");
            }
        }

        BildirimEkle(
            ariza,
            "Ariza durumunuz guncellendi",
            $"{ariza.Baslik}: {DurumMetni(ariza.Durum)}",
            ariza.Durum == ArizaDurumu.Cozuldu
                ? BildirimTuru.ArizaCozuldu
                : BildirimTuru.DurumDegisikligi);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            ariza.Durum == ArizaDurumu.PersonelAtandi
                ? "Uygun personel otomatik olarak atandi."
                : "Ariza durumu basariyla guncellendi.");
    }
    private static bool GecisGecerliMi(
        ArizaDurumu eski,
        ArizaDurumu yeni)
    {
        return (eski, yeni) switch
        {
            (ArizaDurumu.Bildirildi,
                ArizaDurumu.Inceleniyor) => true,

            (ArizaDurumu.PersonelAtandi,
                ArizaDurumu.Islemde) => true,

            (ArizaDurumu.Islemde,
                ArizaDurumu.Cozuldu) => true,

            (ArizaDurumu.TekrarAcildi,
                ArizaDurumu.Inceleniyor) => true,

            _ => false
        };
    }

    private static string DurumMetni(
        ArizaDurumu durum)
    {
        return durum switch
        {
            ArizaDurumu.Bildirildi => "Bildirildi",
            ArizaDurumu.Inceleniyor => "Inceleniyor",
            ArizaDurumu.PersonelAtandi => "Personel atandi",
            ArizaDurumu.Islemde => "Islemde",
            ArizaDurumu.Cozuldu => "Cozuldu",
            ArizaDurumu.Kapatildi => "Kapatildi",
            ArizaDurumu.TekrarAcildi => "Tekrar acildi",
            ArizaDurumu.IptalEdildi => "Iptal edildi",
            _ => "Bilinmiyor"
        };
    }

    private void GecmisEkle(
        Ariza ariza,
        int kullaniciId,
        ArizaDurumu eskiDurum,
        string aciklama)
    {
        _context.ArizaGecmisleri.Add(
            new ArizaGecmisi
            {
                ArizaId = ariza.Id,
                KullaniciId = kullaniciId,
                EskiDurum = eskiDurum,
                YeniDurum = ariza.Durum,
                Aciklama = aciklama
            });
    }

    private void BildirimEkle(
        Ariza ariza,
        string baslik,
        string mesaj,
        BildirimTuru tur)
    {
        _context.Bildirimler.Add(new Bildirim
        {
            KullaniciId = ariza.Ogrenci.KullaniciId,
            ArizaId = ariza.Id,
            Baslik = baslik,
            Mesaj = mesaj,
            Tur = tur,
            OkunduMu = false
        });
    }

    // Arizanin islem gecmisini getir
    public async Task<List<ArizaGecmisModel>?>
        GecmisGetirAsync(
            int arizaId,
            int kullaniciId,
            bool yoneticiMi)
    {
        var sorgu = _context.Arizalar
            .AsNoTracking()
            .Where(x => x.Id == arizaId);

        if (!yoneticiMi)
        {
            sorgu = sorgu.Where(x =>
                x.Ogrenci.KullaniciId == kullaniciId &&
                x.Ogrenci.AktifMi);
        }

        if (!await sorgu.AnyAsync())
        {
            return null;
        }

        return await _context.ArizaGecmisleri
            .AsNoTracking()
            .Where(x => x.ArizaId == arizaId)
            .OrderBy(x => x.OlusturmaTarihi)
            .ThenBy(x => x.Id)
            .Select(x => new ArizaGecmisModel(
                x.Id,
                x.EskiDurum,
                x.YeniDurum,
                x.Aciklama,
                x.OlusturmaTarihi))
            .ToListAsync();
    }
}
