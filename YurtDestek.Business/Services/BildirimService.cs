using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class BildirimService
{
    private readonly YurtDestekDbContext _context;

    public BildirimService(
        YurtDestekDbContext context)
    {
        _context = context;
    }

    public async Task<List<BildirimListeModel>>
        ListeleAsync(int kullaniciId)
    {
        return await _context.Bildirimler
            .AsNoTracking()
            .Where(x => x.KullaniciId == kullaniciId)
            .OrderByDescending(x => x.OlusturmaTarihi)
            .Select(x => new BildirimListeModel(
                x.Id,
                x.ArizaId,
                x.Baslik,
                x.Mesaj,
                x.Tur,
                x.OkunduMu,
                x.OlusturmaTarihi))
            .ToListAsync();
    }

    public async Task<(List<BildirimListeModel> Kayitlar, int Toplam)> SayfalaAsync(
        int kullaniciId, int sayfa, bool sadeceOkunmamis, CancellationToken ct)
    {
        var q = _context.Bildirimler.AsNoTracking().Where(x => x.KullaniciId == kullaniciId);
        if (sadeceOkunmamis) q = q.Where(x => !x.OkunduMu);
        int toplam = await q.CountAsync(ct);
        int atla = Math.Clamp(sayfa,0,Math.Max(0,(toplam-1)/25))*25;
        var liste = await q.OrderByDescending(x => x.OlusturmaTarihi).ThenByDescending(x=>x.Id)
            .Skip(atla).Take(25).Select(x => new BildirimListeModel(x.Id,x.ArizaId,x.Baslik,x.Mesaj,x.Tur,x.OkunduMu,x.OlusturmaTarihi)).ToListAsync(ct);
        return (liste,toplam);
    }

    public async Task<int> OkunmamisSayisiAsync(
        int kullaniciId)
    {
        return await _context.Bildirimler.CountAsync(x =>
            x.KullaniciId == kullaniciId &&
            !x.OkunduMu);
    }

    public async Task<IslemSonucu> OkunduAsync(
        int id,
        int kullaniciId)
    {
        var bildirim = await _context.Bildirimler
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.KullaniciId == kullaniciId);

        if (bildirim == null)
        {
            return new(false,
                "Bildirim bulunamadi.");
        }

        if (!bildirim.OkunduMu)
        {
            bildirim.OkunduMu = true;
            bildirim.OkunmaTarihi = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        return new(true,
            "Bildirim okundu olarak isaretlendi.");
    }

    public async Task<IslemSonucu> TumunuOkuAsync(
        int kullaniciId)
    {
        var bildirimler = await _context.Bildirimler
            .Where(x =>
                x.KullaniciId == kullaniciId &&
                !x.OkunduMu)
            .ToListAsync();

        foreach (var bildirim in bildirimler)
        {
            bildirim.OkunduMu = true;
            bildirim.OkunmaTarihi = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return new(true,
            "Tum bildirimler okundu.");
    }
}