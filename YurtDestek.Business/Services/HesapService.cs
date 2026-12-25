using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Business.Security;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Core.Interfaces;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class HesapService
{
    private readonly YurtDestekDbContext _context;
    private readonly ISifreService _sifreService;
    private readonly DogrulamaKodService _kodService;
    private readonly DogrulamaService _dogrulamaService;

    public HesapService(
        YurtDestekDbContext context,
        ISifreService sifreService,
        DogrulamaKodService kodService,
        DogrulamaService dogrulamaService)
    {
        _context = context;
        _sifreService = sifreService;
        _kodService = kodService;
        _dogrulamaService = dogrulamaService;
    }

    private static bool SifreGecerliMi(string sifre)
    {
        return !string.IsNullOrWhiteSpace(sifre) &&
               sifre.Length >= 12 &&
               sifre.Length <= 128;
    }

    public async Task<IslemSonucu> OgrenciKaydetAsync(
        OgrenciKayitModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Ad) ||
            string.IsNullOrWhiteSpace(model.Soyad) ||
            string.IsNullOrWhiteSpace(model.OgrenciNumarasi) ||
            string.IsNullOrWhiteSpace(model.Telefon))
        {
            return new(false,
                "Lutfen zorunlu alanlari doldurunuz.");
        }

        string numara = model.OgrenciNumarasi.Trim();

        if (numara.Length > 30 ||
            !numara.All(c => c >= '0' && c <= '9'))
        {
            return new(false,
                "Gecersiz ogrenci numarasi.");
        }

        string telefon = model.Telefon
            .Trim()
            .Replace(" ", "")
            .Replace("-", "");

        if (telefon.StartsWith("05") &&
            telefon.Length == 11)
        {
            telefon = "+9" + telefon;
        }
        else if (telefon.StartsWith("5") &&
                 telefon.Length == 10)
        {
            telefon = "+90" + telefon;
        }

        if (telefon.Length != 13 ||
            !telefon.StartsWith("+905") ||
            !telefon.Skip(1).All(c => c >= '0' && c <= '9'))
        {
            return new(false,
                "Gecerli bir telefon numarasi giriniz.");
        }

        await using (var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable))
        {
            bool mevcut = await _context.Kullanicilar
                .AnyAsync(x => x.KullaniciAdi == numara);

            if (mevcut)
            {
                return new(false,
                    "Bu ogrenci numarasi zaten kayitli.");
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
                    x.OdaId == oda.Id && x.AktifMi);

            if (kalanSayisi >= oda.Kapasite)
            {
                return new(false,
                    "Odanin kapasitesi dolu.");
            }

            var yatakHatasi = await YatakAtamaService.KontrolAsync(
                _context, oda, model.YatakNumarasi);
            if (yatakHatasi != null) return new(false, yatakHatasi);

            var kullanici = new Kullanici
            {
                KullaniciAdi = numara,
                Rol = KullaniciRolu.Ogrenci,
                HesapEtkinMi = false,
                AktifMi = true
            };

            var ogrenci = new Ogrenci
            {
                Ad = model.Ad.Trim(),
                Soyad = model.Soyad.Trim(),
                Telefon = telefon,
                OgrenciNumarasi = numara,
                OdaId = model.OdaId,
                YatakNumarasi = model.YatakNumarasi,
                Kullanici = kullanici,
                AktifMi = true
            };

            _context.Ogrenciler.Add(ogrenci);

            try
            {
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                return new(false, "Kayıt sırasında çakışma oluştu. Listeyi yenileyip tekrar deneyin.");
            }
            catch (System.Data.Common.DbException)
            {
                return new(false, "Kayıt sırasında çakışma oluştu. Listeyi yenileyip tekrar deneyin.");
            }
        }

        var yeniKullanici = await _context.Kullanicilar
            .SingleAsync(x => x.KullaniciAdi == numara);

        var smsSonucu =
            await _dogrulamaService.KodGonderAsync(
                yeniKullanici.Id,
                DogrulamaAmaci.HesapEtkinlestirme);

        return new(true,
            smsSonucu.Basarili
                ? "Ogrenci kaydedildi ve kod gonderildi."
                : "Ogrenci kaydedildi ancak SMS gonderilemedi.");
    }

    public async Task<IslemSonucu> KodIsteAsync(
        KodTalepModel model)
    {
        var kullanici = await _context.Kullanicilar
            .FirstOrDefaultAsync(x =>
                x.KullaniciAdi == model.KullaniciAdi.Trim() &&
                x.AktifMi &&
                x.Rol == KullaniciRolu.Ogrenci);

        if (kullanici != null)
        {
            await _dogrulamaService.KodGonderAsync(
                kullanici.Id,
                model.Amac);
        }

        return new(true,
            "Hesabiniz uygunsa dogrulama kodu gonderilecektir.");
    }

    public async Task<IslemSonucu> HesapEtkinlestirAsync(
        SifreBelirlemeModel model)
    {
        return await SifreBelirleAsync(
            model,
            DogrulamaAmaci.HesapEtkinlestirme);
    }

    public async Task<IslemSonucu> SifreSifirlaAsync(
        SifreBelirlemeModel model)
    {
        return await SifreBelirleAsync(
            model,
            DogrulamaAmaci.SifreSifirlama);
    }

    private async Task<IslemSonucu> SifreBelirleAsync(
        SifreBelirlemeModel model,
        DogrulamaAmaci amac)
    {
        if (!SifreGecerliMi(model.YeniSifre))
        {
            return new(false,
                "Sifre 12 ile 128 karakter arasinda olmalidir.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ogrenci = await _context.Ogrenciler
            .Include(x => x.Kullanici)
            .FirstOrDefaultAsync(x =>
                x.OgrenciNumarasi ==
                    model.KullaniciAdi.Trim() &&
                x.AktifMi &&
                x.Kullanici.AktifMi &&
                x.Kullanici.Rol == KullaniciRolu.Ogrenci);

        if (ogrenci == null)
        {
            return new(false,
                "Kod gecersiz veya suresi dolmus.");
        }

        var kullanici = ogrenci.Kullanici;

        if (amac == DogrulamaAmaci.HesapEtkinlestirme &&
            kullanici.HesapEtkinMi)
        {
            return new(false, "Islem gerceklestirilemedi.");
        }

        if (amac == DogrulamaAmaci.SifreSifirlama &&
            !kullanici.HesapEtkinMi)
        {
            return new(false, "Islem gerceklestirilemedi.");
        }

        var kod = await _context.DogrulamaKodlari
            .Where(x =>
                x.KullaniciId == kullanici.Id &&
                x.Amac == amac &&
                !x.KullanildiMi &&
                !x.IptalEdildiMi)
            .OrderByDescending(x => x.OlusturmaTarihi)
            .FirstOrDefaultAsync();

        if (kod == null ||
            !kod.GecerliMi ||
            kod.Telefon != ogrenci.Telefon)
        {
            return new(false,
                "Kod gecersiz veya suresi dolmus.");
        }

        kod.DenemeSayisi++;

        bool dogru = _kodService.KodDogrula(
            model.Kod,
            kod.KodHash,
            kullanici.Id,
            (int)amac);

        if (!dogru)
        {
            if (kod.DenemeSayisi >= 5)
            {
                kod.IptalEdildiMi = true;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new(false,
                "Kod gecersiz veya suresi dolmus.");
        }

        kullanici.SifreHash =
            _sifreService.SifreHashle(model.YeniSifre);

        kullanici.HesapEtkinMi = true;
        kullanici.GuncellemeTarihi = DateTime.UtcNow;

        kod.KullanildiMi = true;
        kod.KullanilmaTarihi = DateTime.UtcNow;

        var digerKodlar = await _context.DogrulamaKodlari
            .Where(x =>
                x.KullaniciId == kullanici.Id &&
                x.Id != kod.Id &&
                !x.KullanildiMi &&
                !x.IptalEdildiMi)
            .ToListAsync();

        foreach (var digerKod in digerKodlar)
        {
            digerKod.IptalEdildiMi = true;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            "Sifreniz basariyla belirlendi.");
    }

    public async Task<GirisSonucu> GirisYapAsync(
        GirisModel model)
    {
        if (string.IsNullOrWhiteSpace(model.KullaniciAdi) ||
            string.IsNullOrWhiteSpace(model.Sifre) ||
            model.Sifre.Length > 128)
        {
            return new(false,
                "Kullanici adi veya sifre hatali.");
        }

        var kullanici = await _context.Kullanicilar
            .FirstOrDefaultAsync(x =>
                x.KullaniciAdi ==
                    model.KullaniciAdi.Trim());

        if (kullanici == null ||
            !kullanici.AktifMi ||
            !kullanici.HesapEtkinMi ||
            kullanici.SifreHash == null ||
            !_sifreService.SifreDogrula(
                model.Sifre, kullanici.SifreHash))
        {
            return new(false,
                "Kullanici adi veya sifre hatali.");
        }

        string? adSoyad = null;

        if (kullanici.Rol == KullaniciRolu.Ogrenci)
        {
            var ogrenci = await _context.Ogrenciler
                .FirstOrDefaultAsync(x =>
                    x.KullaniciId == kullanici.Id &&
                    x.AktifMi);

            adSoyad = ogrenci?.AdSoyad;
        }
        else if (kullanici.Rol == KullaniciRolu.Yonetici)
        {
            var yonetici = await _context.Yoneticiler
                .FirstOrDefaultAsync(x =>
                    x.KullaniciId == kullanici.Id &&
                    x.AktifMi);

            adSoyad = yonetici?.AdSoyad;
        }

        else if(kullanici.Rol==KullaniciRolu.Personel && kullanici.KullaniciAdi.StartsWith("teknik.",StringComparison.Ordinal)
                && int.TryParse(kullanici.KullaniciAdi[7..],out int pid))
        {
            var p=await _context.Personeller.SingleOrDefaultAsync(x=>x.Id==pid && x.AktifMi);
            adSoyad=p?.AdSoyad;
        }
        if (adSoyad == null)
        {
            return new(false, "Giris yapilamadi.");
        }

        kullanici.SonGirisTarihi = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return new(
            true,
            "Giris basarili.",
            kullanici.Id,
            adSoyad,
            kullanici.Rol);
    }
}
