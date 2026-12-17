using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Authorize(Roles = "Yonetici")]
[Route("api/yapay-zeka/ayni-oda")]
public class AyniOdaBenzerArizaController : ControllerBase
{
    private readonly AyniOdaBenzerArizaService _service;

    public AyniOdaBenzerArizaController(
        AyniOdaBenzerArizaService service)
    {
        _service = service;
    }

    [HttpGet("{arizaId:int}")]
    public async Task<IActionResult> Listele(int arizaId)
    {
        var sonuc = await _service.ListeleAsync(arizaId);

        if (sonuc == null)
        {
            return NotFound(new
            {
                mesaj = "Açık arıza kaydı bulunamadı."
            });
        }

        return Ok(sonuc);
    }
}