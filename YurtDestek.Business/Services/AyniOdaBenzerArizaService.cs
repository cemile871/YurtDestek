using Microsoft.EntityFrameworkCore;
using YurtDestek.AI.Services;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class AyniOdaBenzerArizaService
{
    private readonly YurtDestekDbContext _context;
    private readonly MetinBenzerlikService _metin;

    public AyniOdaBenzerArizaService(
        YurtDestekDbContext context,
        MetinBenzerlikService metin)
    {
        _context = context;
        _metin = metin;
    }

    public record BenzerAriza(
        int ArizaId,
        string Baslik,
        string Aciklama,
        int OdaId,
        double BenzerlikYuzdesi);

    private double BenzerlikHesapla(string ilk, string ikinci)
    {
        var a = _metin.NormalizeEt(ilk)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet();

        var b = _metin.NormalizeEt(ikinci)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet();

        int birlesim = a.Union(b).Count();

        if (birlesim == 0)
            return 0;

        return (double)a.Intersect(b).Count() / birlesim;
    }

    public async Task<List<BenzerAriza>?> ListeleAsync(int arizaId)
    {
        var acikArizalar = _context.Arizalar
            .AsNoTracking()
            .Where(x => !x.SilindiMi &&
                (x.Durum == ArizaDurumu.Bildirildi ||
                 x.Durum == ArizaDurumu.Inceleniyor ||
                 x.Durum == ArizaDurumu.PersonelAtandi ||
                 x.Durum == ArizaDurumu.Islemde ||
                 x.Durum == ArizaDurumu.TekrarAcildi));

        var mevcut = await acikArizalar
            .SingleOrDefaultAsync(x => x.Id == arizaId);

        if (mevcut == null)
            return null;

        var arizalar = await acikArizalar
            .Where(x => x.OdaId == mevcut.OdaId &&
                        x.Id != mevcut.Id)
            .ToListAsync();

        string mevcutMetin =
            mevcut.Baslik + " " + mevcut.Aciklama;

        return arizalar
            .Select(x => new BenzerAriza(
                x.Id,
                x.Baslik,
                x.Aciklama,
                x.OdaId,
                Math.Round(BenzerlikHesapla(
                    mevcutMetin,
                    x.Baslik + " " + x.Aciklama) * 100, 2)))
            .Where(x => x.BenzerlikYuzdesi >= 40)
            .OrderByDescending(x => x.BenzerlikYuzdesi)
            .ThenBy(x => x.ArizaId)
            .Take(5)
            .ToList();
    }
}