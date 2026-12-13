using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/ariza")]
[Authorize(Roles = "Ogrenci,Yonetici")]
public class ArizaController : ControllerBase
{
    private readonly ArizaService _arizaService;

    public ArizaController(
        ArizaService arizaService)
    {
        _arizaService = arizaService;
    }

    private int KullaniciId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    private bool YoneticiMi =>
        User.IsInRole("Yonetici");

    [HttpGet]
    public async Task<IActionResult> Listele()
    {
        return Ok(
            await _arizaService.ListeleAsync(
                KullaniciId,
                YoneticiMi));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detay(int id)
    {
        var ariza = await _arizaService.DetayAsync(
            id,
            KullaniciId,
            YoneticiMi);

        if (ariza == null)
        {
            return NotFound(new
            {
                mesaj = "Ariza bulunamadi."
            });
        }

        return Ok(ariza);
    }

    [Authorize(Roles = "Ogrenci")]
    [HttpPost]
    public async Task<IActionResult> Ekle(
        ArizaKayitModel model)
    {
        var sonuc = await _arizaService.EkleAsync(
            KullaniciId,
            model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [Authorize(Roles = "Ogrenci")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Guncelle(
        int id,
        ArizaGuncelleModel model)
    {
        var sonuc = await _arizaService.GuncelleAsync(
            id,
            KullaniciId,
            model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [Authorize(Roles = "Ogrenci")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _arizaService.SilAsync(
            id,
            KullaniciId);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }
}