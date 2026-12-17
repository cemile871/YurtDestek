using Microsoft.EntityFrameworkCore;
using YurtDestek.AI.Services;
using YurtDestek.Business.Models;
using YurtDestek.Core.Enums;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class BenzerArizaService
{
    private readonly YurtDestekDbContext _context;

    private readonly MetinBenzerlikService
        _metinBenzerlik;

    public BenzerArizaService(
        YurtDestekDbContext context,
        MetinBenzerlikService metinBenzerlik)
    {
        _context = context;
        _metinBenzerlik = metinBenzerlik;
    }

    public async Task<List<BenzerArizaListeModel>>
        BenzerArizalariBulAsync(
            int kullaniciId,
            BenzerArizaSorguModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Baslik) ||
            string.IsNullOrWhiteSpace(model.Aciklama))
        {
            return new();
        }

        string yeniMetin =
            model.Baslik + " " + model.Aciklama;

        var arizalar = await _context.Arizalar
            .AsNoTracking()
            .Where(x =>
                x.Ogrenci.KullaniciId == kullaniciId &&
                x.Ogrenci.AktifMi &&
                x.Ogrenci.Kullanici.AktifMi &&
                x.Durum != ArizaDurumu.Cozuldu &&
                x.Durum != ArizaDurumu.Kapatildi &&
                x.Durum != ArizaDurumu.IptalEdildi)
            .Select(x => new
            {
                x.Id,
                x.Baslik,
                x.Aciklama,
                Kategori = x.Kategori.Ad,
                x.OlusturmaTarihi
            })
            .ToListAsync();

        return arizalar
            .Select(x => new BenzerArizaListeModel(
                x.Id,
                x.Baslik,
                x.Aciklama,
                x.Kategori,
                Math.Round(
                    _metinBenzerlik.BenzerlikHesapla(
                        yeniMetin,
                        x.Baslik + " " + x.Aciklama)
                    * 100, 2),
                x.OlusturmaTarihi))
            .Where(x => x.BenzerlikPuani >= 40)
            .OrderByDescending(x => x.BenzerlikPuani)
            .Take(5)
            .ToList();
    }
}