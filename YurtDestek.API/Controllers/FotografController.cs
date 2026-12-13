using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/fotograf")]
[Authorize(Roles = "Ogrenci,Yonetici")]
public class FotografController : ControllerBase
{
    private readonly FotografService _service;

    public FotografController(
        FotografService service)
    {
        _service = service;
    }

    private int KullaniciId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    [Authorize(Roles = "Ogrenci")]
    [HttpPost("{arizaId:int}")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = 5 * 1024 * 1024)]
    public async Task<IActionResult> Ekle(
        int arizaId,
        [FromForm] IFormFile dosya)
    {
        if (dosya == null ||
            dosya.Length == 0 ||
            dosya.Length > FotografService.MaksimumBoyut)
        {
            return BadRequest(new
            {
                mesaj = "Gecerli bir fotograf seciniz. En fazla 5 MB."
            });
        }

        using var memory = new MemoryStream();

        await dosya.CopyToAsync(memory);

        var sonuc = await _service.EkleAsync(
            arizaId,
            KullaniciId,
            dosya.FileName,
            memory.ToArray());

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [HttpGet("ariza/{arizaId:int}")]
    public async Task<IActionResult> Listele(
        int arizaId)
    {
        var sonuc = await _service.ListeleAsync(
            arizaId,
            KullaniciId,
            User.IsInRole("Yonetici"));

        if (sonuc == null)
        {
            return NotFound();
        }

        return Ok(sonuc);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Goruntule(int id)
    {
        var sonuc = await _service.FotografGetirAsync(
            id,
            KullaniciId,
            User.IsInRole("Yonetici"));

        if (sonuc == null)
        {
            return NotFound();
        }

        Response.Headers["Cache-Control"] = "no-store";

        Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        return File(
            sonuc.Value.Veri,
            sonuc.Value.Tur);
    }

    [Authorize(Roles = "Ogrenci")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _service.SilAsync(
            id,
            KullaniciId);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }
}