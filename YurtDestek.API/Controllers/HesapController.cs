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
            .Select(x => new { x.OgrenciNumarasi, x.Oda.Blok, x.Oda.OdaNumarasi, x.YatakNumarasi })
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
            yatakNumarasi = ogrenci?.YatakNumarasi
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
