using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YurtDestek.AI.Services;
using YurtDestek.Data.Context;

namespace YurtDestek.API.Controllers;

[ApiController]
[Authorize(Roles = "Ogrenci")]
[Route("api/yapay-zeka/kategori-tahmin")]
public class KategoriTahminController(
    KategoriTahminService model,
    YurtDestekDbContext db) : ControllerBase
{
    public record Istek(
        string Baslik,
        string Aciklama);

    [HttpPost]
    public async Task<IActionResult> Tahmin(Istek istek)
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

        var ad = model.TahminEt(
            istek.Baslik + " " + istek.Aciklama);

        var kategori = await db.Kategoriler
            .AsNoTracking()
            .Where(x => x.AktifMi && x.Ad == ad)
            .Select(x => new
            {
                x.Id,
                x.Ad
            })
            .FirstOrDefaultAsync();

        return Ok(new
        {
            oneriVar = kategori != null,
            kategoriId = kategori?.Id,
            kategori = kategori?.Ad
        });
    }
}