using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/degerlendirme")]
[Authorize(Roles = "Ogrenci,Yonetici")]
public class DegerlendirmeController : ControllerBase
{
    private readonly DegerlendirmeService _service;

    public DegerlendirmeController(
        DegerlendirmeService service)
    {
        _service = service;
    }

    private int KullaniciId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    [Authorize(Roles = "Ogrenci")]
    [HttpPost("{id:int}/onayla")]
    public async Task<IActionResult> Onayla(
        int id,
        DegerlendirmeKayitModel model)
    {
        var sonuc = await _service.OnaylaAsync(
            id,
            KullaniciId,
            model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [Authorize(Roles = "Ogrenci")]
    [HttpPost("{id:int}/tekrar-ac")]
    public async Task<IActionResult> TekrarAc(
        int id,
        ArizaTekrarAcModel model)
    {
        var sonuc = await _service.TekrarAcAsync(
            id,
            KullaniciId,
            model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [Authorize(Roles = "Yonetici")]
    [HttpGet]
    public async Task<IActionResult> Listele()
    {
        return Ok(
            await _service.ListeleAsync());
    }
}