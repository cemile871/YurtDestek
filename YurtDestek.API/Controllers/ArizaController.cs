using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Models;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/ariza")]
[Authorize(Roles = "Ogrenci,Yonetici")]
public class ArizaController : ControllerBase
{
    private readonly ArizaService _arizaService;

    public ArizaController(
        ArizaService arizaService)
    {
        _arizaService = arizaService;
    }

    private int KullaniciId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    private bool YoneticiMi =>
        User.IsInRole("Yonetici");

    [HttpGet]
    public async Task<IActionResult> Listele()
    {
        return Ok(
            await _arizaService.ListeleAsync(
                KullaniciId,
                YoneticiMi));
    }

    [HttpGet("sayfa")]
    public async Task<IActionResult> Sayfa([FromQuery] int sayfa = 0, [FromQuery] int durum = 0,
        [FromQuery] int oncelik = 0, [FromQuery] int siralama = 0,
        [FromQuery] string? kategori = null, [FromQuery] string? blok = null,
        [FromQuery] string? personel = null, [FromQuery] string? arama = null,
        [FromQuery] int sayfaBoyutu = 50, CancellationToken ct = default)
    {
        if (arama?.Length > 200 || kategori?.Length > 100 || blok?.Length > 50 || personel?.Length > 210)
            return BadRequest(new { mesaj = "Filtre uzunluğu geçersiz." });
        return Ok(await _arizaService.SayfalaAsync(KullaniciId, YoneticiMi,
            sayfa, durum, oncelik, siralama, kategori, blok, personel, arama, ct, sayfaBoyutu));
    }

    [Authorize(Roles = "Yonetici")]
    [HttpGet("gecmis/{tur}/{kayitId:int}")]
    public async Task<IActionResult> KayitGecmisi(string tur, int kayitId, [FromQuery] int sayfa = 0, [FromQuery] int durum = 0,
        [FromQuery] int oncelik = 0, [FromQuery] int siralama = 0,
        [FromQuery] string? kategori = null, [FromQuery] string? blok = null,
        [FromQuery] string? personel = null, [FromQuery] string? arama = null,
        [FromQuery] int sayfaBoyutu = 50, CancellationToken ct = default)
    {
        if (kayitId <= 0 || (tur != "oda" && tur != "ogrenci")) return BadRequest();
        if (arama?.Length > 200 || kategori?.Length > 100 || blok?.Length > 50 || personel?.Length > 210)
            return BadRequest(new { mesaj = "Filtre uzunluğu geçersiz." });
        return Ok(await _arizaService.SayfalaAsync(KullaniciId, YoneticiMi,
            sayfa, durum, oncelik, siralama, kategori, blok, personel, arama, ct, sayfaBoyutu,
            tur == "oda" ? kayitId : null, tur == "ogrenci" ? kayitId : null));
    }

    [Authorize(Roles = "Yonetici")]
    [HttpGet("operasyon")]
    public async Task<IActionResult> Operasyon(CancellationToken ct) =>
        Ok(await _arizaService.OperasyonAsync(ct));

    [Authorize(Roles="Yonetici")]
    [HttpGet("analiz")]
    public async Task<IActionResult> Analiz([FromServices] YurtDestek.Data.Context.YurtDestekDbContext db,CancellationToken ct)
    {
        var q=db.Arizalar.AsNoTracking();
        var tarih=DateTime.UtcNow.AddHours(3);
        var ilk=new DateTime(tarih.Year,tarih.Month,1,0,0,0,DateTimeKind.Utc).AddMonths(-5);
        var aylik=await q.Where(x=>x.OlusturmaTarihi>=ilk.AddHours(-3)).GroupBy(x=>x.OlusturmaTarihi.AddHours(3).Month)
            .Select(g=>new{Ay=g.Key,Sayi=g.Count()}).ToListAsync(ct);
        var aylar=Enumerable.Range(0,6).Select(i=>{var a=ilk.AddMonths(i);return new{Ad=a.ToString("MM.yy"),Sayi=aylik.FirstOrDefault(z=>z.Ay==a.Month)?.Sayi??0};}).ToList();
        var kategoriler=await q.GroupBy(x=>x.Kategori.Ad).Select(g=>new{Ad=g.Key,Sayi=g.Count()}).OrderByDescending(x=>x.Sayi).ThenBy(x=>x.Ad).ToListAsync(ct);
        var kat=await q.GroupBy(x=>x.Oda.Kat).Select(g=>new{Kat=g.Key,Sayi=g.Count()}).OrderByDescending(x=>x.Sayi).ThenBy(x=>x.Kat).Take(8).ToListAsync(ct);
        var cozum=q.Where(x=>x.CozulmeTarihi!=null && (x.Durum==YurtDestek.Core.Enums.ArizaDurumu.Cozuldu || x.Durum==YurtDestek.Core.Enums.ArizaDurumu.Kapatildi));
        var saat=await cozum.Select(x=>(double?)(x.CozulmeTarihi!.Value-x.OlusturmaTarihi).TotalHours).AverageAsync(ct);
        return Ok(new{Toplam=await q.CountAsync(ct),Cozulen=await cozum.CountAsync(ct),Saat=saat,Aylar=aylar,Kategoriler=kategoriler,Katlar=kat.Select(x=>new{Ad=x.Kat+". kat",x.Sayi})});
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detay(int id)
    {
        var ariza = await _arizaService.DetayAsync(
            id,
            KullaniciId,
            YoneticiMi);

        if (ariza == null)
        {
            return NotFound(new
            {
                mesaj = "Ariza bulunamadi."
            });
        }

        return Ok(ariza);
    }

    [Authorize(Roles = "Ogrenci")]
    [HttpPost]
    public async Task<IActionResult> Ekle(
        ArizaKayitModel model)
    {
        var sonuc = await _arizaService.EkleAsync(
            KullaniciId,
            model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [Authorize(Roles = "Ogrenci")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Guncelle(
        int id,
        ArizaGuncelleModel model)
    {
        var sonuc = await _arizaService.GuncelleAsync(
            id,
            KullaniciId,
            model);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }

    [Authorize(Roles = "Ogrenci")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _arizaService.SilAsync(
            id,
            KullaniciId);

        return sonuc.Basarili
            ? Ok(sonuc)
            : BadRequest(sonuc);
    }
}
