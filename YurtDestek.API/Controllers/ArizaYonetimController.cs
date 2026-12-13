using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/ariza-yonetim")]
[Authorize(Roles = "Ogrenci,Yonetici")]
public class ArizaYonetimController : ControllerBase
{
    private readonly ArizaYonetimService _service;

    public ArizaYonetimController(
        ArizaYonetimService service)
    {
        _service = service;
    }

    private int KullaniciId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    [Authorize(Roles = "Yonetici")]
    [HttpGet("{id:int}/personel-oneri")]
    public async Task<IActionResult> PersonelOner(
        int id)
    {
        return Ok(
            await _service.PersonelOnerAsync(id));
    }

    [Authorize(Roles = "Yonetici")]
    [HttpPut("{id:int}/personel-ata")]
    public async Task<IActionResult> PersonelAta(
        int id,
        PersonelAtamaModel model)
    {
        var sonuc = await _service.PersonelAtaAsync(
            id,
            KullaniciId,
            model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [Authorize(Roles = "Yonetici")]
    [HttpPut("{id:int}/durum")]
    public async Task<IActionResult> DurumDegistir(
        int id,
        ArizaDurumModel model)
    {
        var sonuc = await _service.DurumDegistirAsync(
            id,
            KullaniciId,
            model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpGet("{id:int}/gecmis")]
    public async Task<IActionResult> Gecmis(int id)
    {
        var sonuc = await _service.GecmisGetirAsync(
            id,
            KullaniciId,
            User.IsInRole("Yonetici"));

        if (sonuc == null)
        {
            return NotFound(new
            {
                mesaj = "Ariza bulunamadi."
            });
        }

        return Ok(sonuc);
    }
}