using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/kategori")]
[Authorize(Roles = "Ogrenci,Yonetici")]
public class KategoriController : ControllerBase
{
    private readonly PersonelService _personelService;

    public KategoriController(
        PersonelService personelService)
    {
        _personelService = personelService;
    }

    [HttpGet]
    public async Task<IActionResult> Listele()
    {
        return Ok(
            await _personelService
                .KategorileriGetirAsync());
    }
}