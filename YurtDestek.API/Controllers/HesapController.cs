using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using YurtDestek.API.Security;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;
using YurtDestek.Data.Context;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/hesap")]
public class HesapController : ControllerBase
{
    private readonly HesapService _hesapService;
    private readonly JwtService _jwtService;
    private readonly YurtDestekDbContext _context;

    public HesapController(
        HesapService hesapService,
        JwtService jwtService,
        YurtDestekDbContext context)
    {
        _hesapService = hesapService;
        _jwtService = jwtService;
        _context = context;
    }

    [AllowAnonymous]
    [EnableRateLimiting("hesap")]
    [HttpPost("giris")]
    public async Task<IActionResult> Giris(
        GirisModel model)
    {
        var sonuc = await _hesapService
            .GirisYapAsync(model);

        if (!sonuc.Basarili)
        {
            return Unauthorized(new
            {
                mesaj = sonuc.Mesaj
            });
        }

        var kullanici = await _context.Kullanicilar
            .SingleAsync(x =>
                x.Id == sonuc.KullaniciId);

        string token =
            _jwtService.TokenUret(kullanici);

        return Ok(new
        {
            basarili = true,
            token,
            kullaniciId = kullanici.Id,
            adSoyad = sonuc.AdSoyad,
            rol = kullanici.Rol.ToString(),
            gecerlilikDakika = 60
        });
    }

    [Authorize(Roles = "Yonetici")]
    [HttpPost("ogrenci-kaydet")]
    public async Task<IActionResult> OgrenciKaydet(
        OgrenciKayitModel model)
    {
        var sonuc = await _hesapService
            .OgrenciKaydetAsync(model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [AllowAnonymous]
    [EnableRateLimiting("hesap")]
    [HttpPost("kod-iste")]
    public async Task<IActionResult> KodIste(
        KodTalepModel model)
    {
        var sonuc = await _hesapService
            .KodIsteAsync(model);

        return Ok(sonuc);
    }

    [AllowAnonymous]
    [EnableRateLimiting("hesap")]
    [HttpPost("hesap-etkinlestir")]
    public async Task<IActionResult> HesapEtkinlestir(
        SifreBelirlemeModel model)
    {
        var sonuc = await _hesapService
            .HesapEtkinlestirAsync(model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [AllowAnonymous]
    [EnableRateLimiting("hesap")]
    [HttpPost("sifre-sifirla")]
    public async Task<IActionResult> SifreSifirla(
        SifreBelirlemeModel model)
    {
        var sonuc = await _hesapService
            .SifreSifirlaAsync(model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [Authorize]
    [HttpGet("ben")]
    public async Task<IActionResult> Ben()
    {
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id);
        var ogrenci = await _context.Ogrenciler.AsNoTracking()
            .Where(x => x.KullaniciId == id && x.AktifMi && x.Kullanici.AktifMi)
            .Select(x => new { x.OgrenciNumarasi, x.Oda.Blok, x.Oda.OdaNumarasi, x.YatakNumarasi, x.Oda.Kat, x.Telefon, x.Kullanici.HesapEtkinMi })
            .FirstOrDefaultAsync();
        if (User.IsInRole("Ogrenci") && ogrenci == null) return Unauthorized();
        return Ok(new
        {
            kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier),

            kullaniciAdi = User.Identity?.Name,

            rol = User.FindFirstValue(
                ClaimTypes.Role),
            ogrenciNumarasi = ogrenci?.OgrenciNumarasi,
            blok = ogrenci?.Blok,
            odaNumarasi = ogrenci?.OdaNumarasi,
            yatakNumarasi = ogrenci?.YatakNumarasi,
            kat = ogrenci?.Kat,
            telefon = User.IsInRole("Ogrenci") ? ogrenci?.Telefon : null,
            telefonMaskesi = YurtDestek.Core.Enums.RaporKurallari.TelefonMaskele(ogrenci?.Telefon),
            hesapEtkinMi = ogrenci?.HesapEtkinMi
        });
    }

    [Authorize(Roles = "Yonetici")]
    [HttpGet("yonetici-test")]
    public IActionResult YoneticiTest()
    {
        return Ok(new
        {
            mesaj = "Yonetici yetkisi dogrulandi."
        });
    }
}

[ApiController]
[Route("api/teknik")]
[Authorize(Roles="Personel")]
public sealed class TeknikController(YurtDestekDbContext db, ArizaYonetimService servis):ControllerBase
{
    private int No => User.Identity?.Name is string ad && ad.StartsWith("teknik.",StringComparison.Ordinal)
        && int.TryParse(ad[7..],out int id) ? id : -1;
    [HttpGet("profil")]
    public async Task<IActionResult> Profil()
    {
        int pid=No;
        var sonuc=await db.Personeller.Where(x=>x.Id==pid && x.AktifMi).Select(x=>new{x.UzmanlikAlani,x.Telefon,x.MusaitMi}).SingleOrDefaultAsync();
        if(sonuc==null)return Forbid();
        return Ok(sonuc);
    }
    [HttpGet]
    public async Task<IActionResult> Liste()
    {
        var p=await db.Personeller.Include(x=>x.UzmanlikKategorileri).SingleOrDefaultAsync(x=>x.Id==No && x.AktifMi);
        if(p==null)return Forbid();
        var ids=p.UzmanlikKategorileri.Select(x=>x.Id).ToArray();
        var q=db.Arizalar.AsNoTracking().Where(x=>x.PersonelId==p.Id ||
           (p.MusaitMi && x.PersonelId==null && x.Durum==ArizaDurumu.Inceleniyor && ids.Contains(x.KategoriId)));
        return Ok(await q.OrderByDescending(x=>x.Oncelik).ThenByDescending(x=>x.Id)
           .Select(x=>new{x.Id,x.Baslik,x.Aciklama,Oda=x.Oda.Blok+"-"+x.Oda.OdaNumarasi,x.Durum,x.Oncelik,x.OlusturmaTarihi,Kategori=x.Kategori.Ad,x.CozumAciklamasi}).ToListAsync());
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Islem(int id,ArizaDurumModel model)
    {
        if(No<=0 || model.Durum is not (ArizaDurumu.PersonelAtandi or ArizaDurumu.Islemde or ArizaDurumu.Cozuldu))return Forbid();
        var r=await servis.DurumDegistirAsync(id,int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),model,No);
        if(!r.Basarili)return BadRequest(r);
        return Ok(r);
    }
}

[ApiController]
[Route("api/teknik-hesap")]
[Authorize(Roles="Yonetici")]
public sealed class TeknikHesapController(YurtDestekDbContext db,YurtDestek.Core.Interfaces.ISifreService hash):ControllerBase
{
    public record Parola(string Sifre);
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Kaydet(int id,Parola veri)
    {
        if(string.IsNullOrWhiteSpace(veri.Sifre) || veri.Sifre.Length is <12 or >128 ||
           !await db.Personeller.AnyAsync(x=>x.AktifMi && x.Id==id))return BadRequest(new IslemSonucu(false,"Etkin personel ve 12–128 karakterlik parola gerekli."));
        var ad="teknik."+id;
        var u=await db.Kullanicilar.SingleOrDefaultAsync(x=>x.KullaniciAdi==ad);
        if(u==null){u=new Kullanici{KullaniciAdi=ad,Rol=KullaniciRolu.Personel};db.Kullanicilar.Add(u);}
        if(u.Rol!=KullaniciRolu.Personel)return Conflict();
        u.SifreHash=hash.SifreHashle(veri.Sifre);u.HesapEtkinMi=u.AktifMi=true;
        await db.SaveChangesAsync();
        return Ok(new IslemSonucu(true,ad));
    }
}
