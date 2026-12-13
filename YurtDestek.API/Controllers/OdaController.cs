using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/oda")]
[Authorize(Roles = "Yonetici")]
public class OdaController : ControllerBase
{
    private readonly OdaService _odaService;

    public OdaController(OdaService odaService)
    {
        _odaService = odaService;
    }

    [HttpGet]
    public async Task<IActionResult> Listele()
    {
        return Ok(await _odaService.ListeleAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Ekle(
        OdaKayitModel model)
    {
        var sonuc = await _odaService.EkleAsync(model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Guncelle(
        int id,
        OdaKayitModel model)
    {
        var sonuc = await _odaService
            .GuncelleAsync(id, model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Pasiflestir(int id)
    {
        var sonuc = await _odaService
            .PasiflestirAsync(id);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpPut("{id:int}/aktiflestir")]
    public async Task<IActionResult> Aktiflestir(int id)
    {
        var sonuc = await _odaService
            .AktiflestirAsync(id);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }
}