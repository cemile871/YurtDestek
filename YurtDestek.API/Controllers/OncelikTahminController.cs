using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.AI.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Authorize(Roles = "Ogrenci")]
[Route("api/yapay-zeka/oncelik-tahmin")]
public class OncelikTahminController : ControllerBase
{
    private readonly OncelikTahminService _service;

    public OncelikTahminController(
        OncelikTahminService service)
    {
        _service = service;
    }

    public record Istek(string Baslik, string Aciklama);

    [HttpPost]
    public IActionResult Tahmin(Istek istek)
    {
        if (string.IsNullOrWhiteSpace(istek.Baslik) ||
            istek.Baslik.Length > 200 ||
            string.IsNullOrWhiteSpace(istek.Aciklama) ||
            istek.Aciklama.Length > 4000)
        {
            return BadRequest(new
            {
                mesaj = "Başlık ve açıklamayı kontrol edin."
            });
        }

        var sonuc = _service.TahminEt(
            istek.Baslik, istek.Aciklama);

        return Ok(new
        {
            oncelikId = (int)sonuc.Oncelik,
            oncelik = sonuc.Oncelik.ToString(),
            gerekce = sonuc.Gerekce
        });
    }
}