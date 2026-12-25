using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/bildirim")]
[Authorize(Roles = "Ogrenci,Yonetici")]
public class BildirimController : ControllerBase
{
    private readonly BildirimService _service;

    public BildirimController(
        BildirimService service)
    {
        _service = service;
    }

    private int KullaniciId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Listele()
    {
        return Ok(
            await _service.ListeleAsync(KullaniciId));
    }

    [HttpGet("sayfa")]
    public async Task<IActionResult> Sayfa(int sayfa = 0, bool okunmamis = false, CancellationToken ct = default)
    {
        var sonuc = await _service.SayfalaAsync(KullaniciId,sayfa,okunmamis,ct);
        return Ok(new { sonuc.Kayitlar, sonuc.Toplam, Okunmamis = await _service.OkunmamisSayisiAsync(KullaniciId) });
    }

    [HttpGet("okunmamis-sayisi")]
    public async Task<IActionResult> OkunmamisSayisi()
    {
        int sayi =
            await _service.OkunmamisSayisiAsync(
                KullaniciId);

        return Ok(new { sayi });
    }

    [HttpPut("{id:int}/okundu")]
    public async Task<IActionResult> Okundu(int id)
    {
        var sonuc = await _service.OkunduAsync(
            id,
            KullaniciId);

        return sonuc.Basarili
            ? Ok(sonuc)
            : NotFound(sonuc);
    }

    [HttpPut("tumunu-oku")]
    public async Task<IActionResult> TumunuOku()
    {
        return Ok(
            await _service.TumunuOkuAsync(
                KullaniciId));
    }
}