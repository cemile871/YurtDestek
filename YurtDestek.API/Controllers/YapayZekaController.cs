using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/yapay-zeka")]
[Authorize(Roles = "Ogrenci")]
public class YapayZekaController : ControllerBase
{
    private readonly BenzerArizaService _service;

    public YapayZekaController(
        BenzerArizaService service)
    {
        _service = service;
    }

    private int KullaniciId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    [HttpPost("benzer-arizalar")]
    public async Task<IActionResult>
        BenzerArizalar(
            BenzerArizaSorguModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Baslik) ||
            string.IsNullOrWhiteSpace(model.Aciklama))
        {
            return BadRequest(new
            {
                mesaj = "Baslik ve aciklama zorunludur."
            });
        }

        if (model.Baslik.Length > 200 ||
            model.Aciklama.Length > 4000)
        {
            return BadRequest(new
            {
                mesaj = "Metin uzunlugu siniri asildi."
            });
        }

        var sonuc =
            await _service.BenzerArizalariBulAsync(
                KullaniciId,
                model);

        return Ok(sonuc);
    }
}