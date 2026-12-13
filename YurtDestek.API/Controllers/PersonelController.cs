using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/personel")]
[Authorize(Roles = "Yonetici")]
public class PersonelController : ControllerBase
{
    private readonly PersonelService _personelService;

    public PersonelController(
        PersonelService personelService)
    {
        _personelService = personelService;
    }

    [HttpGet]
    public async Task<IActionResult> Listele()
    {
        return Ok(
            await _personelService.ListeleAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Ekle(
        PersonelKayitModel model)
    {
        var sonuc = await _personelService
            .EkleAsync(model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Guncelle(
        int id,
        PersonelKayitModel model)
    {
        var sonuc = await _personelService
            .GuncelleAsync(id, model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpPut("{id:int}/musaitlik")]
    public async Task<IActionResult> MusaitlikDegistir(
        int id,
        PersonelMusaitlikModel model)
    {
        var sonuc = await _personelService
            .MusaitlikDegistirAsync(id, model.MusaitMi);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Pasiflestir(int id)
    {
        var sonuc = await _personelService
            .PasiflestirAsync(id);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpPut("{id:int}/aktiflestir")]
    public async Task<IActionResult> Aktiflestir(int id)
    {
        var sonuc = await _personelService
            .AktiflestirAsync(id);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }
}