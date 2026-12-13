using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/ogrenci")]
[Authorize(Roles = "Yonetici")]
public class OgrenciController : ControllerBase
{
    private readonly OgrenciService _ogrenciService;

    public OgrenciController(
        OgrenciService ogrenciService)
    {
        _ogrenciService = ogrenciService;
    }

    [HttpGet]
    public async Task<IActionResult> Listele()
    {
        return Ok(
            await _ogrenciService.ListeleAsync());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Guncelle(
        int id,
        OgrenciGuncelleModel model)
    {
        var sonuc = await _ogrenciService
            .GuncelleAsync(id, model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Pasiflestir(int id)
    {
        var sonuc = await _ogrenciService
            .PasiflestirAsync(id);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }
}