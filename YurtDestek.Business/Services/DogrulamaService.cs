using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Business.Security;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Core.Interfaces;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class DogrulamaService
{
    private readonly YurtDestekDbContext _context;
    private readonly DogrulamaKodService _kodService;
    private readonly ISmsService _smsService;

    public DogrulamaService(
        YurtDestekDbContext context,
        DogrulamaKodService kodService,
        ISmsService smsService)
    {
        _context = context;
        _kodService = kodService;
        _smsService = smsService;
    }

    public async Task<IslemSonucu> KodGonderAsync(
        int kullaniciId,
        DogrulamaAmaci amac)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ogrenci = await _context.Ogrenciler
            .Include(x => x.Kullanici)
            .FirstOrDefaultAsync(x =>
                x.KullaniciId == kullaniciId);

        if (ogrenci == null ||
            !ogrenci.AktifMi ||
            !ogrenci.Kullanici.AktifMi ||
            ogrenci.Kullanici.Rol != KullaniciRolu.Ogrenci)
        {
            return new(false, "Islem gerceklestirilemedi.");
        }

        if (amac == DogrulamaAmaci.HesapEtkinlestirme &&
            ogrenci.Kullanici.HesapEtkinMi)
        {
            return new(false, "Hesap zaten etkin.");
        }

        if (amac == DogrulamaAmaci.SifreSifirlama &&
            !ogrenci.Kullanici.HesapEtkinMi)
        {
            return new(false, "Hesap henuz etkin degil.");
        }

        if (!Enum.IsDefined(amac))
        {
            return new(false, "Gecersiz islem.");
        }

        DateTime simdi = DateTime.UtcNow;

        var sonKod = await _context.DogrulamaKodlari
            .Where(x => x.KullaniciId == kullaniciId)
            .OrderByDescending(x => x.OlusturmaTarihi)
            .FirstOrDefaultAsync();

        if (sonKod != null &&
            sonKod.OlusturmaTarihi > simdi.AddSeconds(-60))
        {
            return new(false,
                "Yeni kod istemeden once 60 saniye bekleyiniz.");
        }

        int saatlikKodSayisi =
            await _context.DogrulamaKodlari.CountAsync(x =>
                x.KullaniciId == kullaniciId &&
                x.OlusturmaTarihi >= simdi.AddHours(-1));

        if (saatlikKodSayisi >= 5)
        {
            return new(false,
                "Kod isteme sinirina ulastiniz.");
        }

        var eskiKodlar = await _context.DogrulamaKodlari
            .Where(x =>
                x.KullaniciId == kullaniciId &&
                !x.KullanildiMi &&
                !x.IptalEdildiMi)
            .ToListAsync();

        foreach (var eskiKod in eskiKodlar)
        {
            eskiKod.IptalEdildiMi = true;
            eskiKod.GuncellemeTarihi = simdi;
        }

        string kod = _kodService.KodUret();

        var yeniKod = new DogrulamaKodu
        {
            KullaniciId = kullaniciId,
            Telefon = ogrenci.Telefon,
            Amac = amac,
            KodHash = _kodService.KodHashle(
                kod, kullaniciId, (int)amac),
            OlusturmaTarihi = simdi,
            SonGecerlilikTarihi = simdi.AddMinutes(5)
        };

        _context.DogrulamaKodlari.Add(yeniKod);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        string mesaj =
            $"YurtDestek dogrulama kodunuz: {kod}. " +
            "Kod 5 dakika gecerlidir. " +
            "Kimseyle paylasmayiniz.";

        bool gonderildi = await _smsService.SmsGonderAsync(
            ogrenci.Telefon, mesaj);

        if (!gonderildi)
        {
            yeniKod.IptalEdildiMi = true;
            await _context.SaveChangesAsync();

            return new(false, "SMS gonderilemedi.");
        }

        return new(true, "Dogrulama kodu gonderildi.");
    }
}