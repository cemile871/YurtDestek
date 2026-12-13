using System.Data;
using Microsoft.EntityFrameworkCore;
using YurtDestek.Business.Models;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Enums;
using YurtDestek.Data.Context;

namespace YurtDestek.Business.Services;

public class DegerlendirmeService
{
    private readonly YurtDestekDbContext _context;

    public DegerlendirmeService(
        YurtDestekDbContext context)
    {
        _context = context;
    }

    // Arizayi onayla ve degerlendir
    public async Task<IslemSonucu> OnaylaAsync(
        int arizaId,
        int kullaniciId,
        DegerlendirmeKayitModel model)
    {
        if (model.Puan < 1 || model.Puan > 5)
        {
            return new(false,
                "Puan 1 ile 5 arasinda olmalidir.");
        }

        if (model.Yorum != null &&
            model.Yorum.Length > 2000)
        {
            return new(false,
                "Yorum en fazla 2000 karakter olabilir.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ariza = await _context.Arizalar
            .Include(x => x.Degerlendirme)
            .FirstOrDefaultAsync(x =>
                x.Id == arizaId &&
                x.Ogrenci.KullaniciId == kullaniciId &&
                x.Ogrenci.AktifMi &&
                x.Ogrenci.Kullanici.AktifMi);

        if (ariza == null)
        {
            return new(false,
                "Ariza bulunamadi.");
        }

        if (ariza.Durum != ArizaDurumu.Cozuldu)
        {
            return new(false,
                "Yalnizca cozulen arizalar onaylanabilir.");
        }

        if (ariza.Degerlendirme != null)
        {
            return new(false,
                "Bu ariza daha once degerlendirildi.");
        }

        var degerlendirme = new Degerlendirme
        {
            ArizaId = ariza.Id,
            OgrenciId = ariza.OgrenciId,
            Puan = model.Puan,
            Yorum = model.Yorum?.Trim()
        };

        _context.Degerlendirmeler.Add(degerlendirme);

        ariza.Durum = ArizaDurumu.Kapatildi;
        ariza.GuncellemeTarihi = DateTime.UtcNow;

        _context.ArizaGecmisleri.Add(
            new ArizaGecmisi
            {
                ArizaId = ariza.Id,
                KullaniciId = kullaniciId,
                EskiDurum = ArizaDurumu.Cozuldu,
                YeniDurum = ArizaDurumu.Kapatildi,
                Aciklama =
                    $"Ogrenci cozumu onayladi. Puan: {model.Puan}/5"
            });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            "Ariza onaylandi. Degerlendirmeniz icin tesekkurler.");
    }

    // Cozulmeyen arizayi tekrar ac
    public async Task<IslemSonucu> TekrarAcAsync(
        int arizaId,
        int kullaniciId,
        ArizaTekrarAcModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Aciklama) ||
            model.Aciklama.Trim().Length < 5 ||
            model.Aciklama.Length > 2000)
        {
            return new(false,
                "Sorunun neden devam ettigini aciklayiniz.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var ariza = await _context.Arizalar
            .FirstOrDefaultAsync(x =>
                x.Id == arizaId &&
                x.Ogrenci.KullaniciId == kullaniciId &&
                x.Ogrenci.AktifMi &&
                x.Ogrenci.Kullanici.AktifMi);

        if (ariza == null)
        {
            return new(false,
                "Ariza bulunamadi.");
        }

        if (ariza.Durum != ArizaDurumu.Cozuldu)
        {
            return new(false,
                "Yalnizca cozulen arizalar tekrar acilabilir.");
        }

        ariza.Durum = ArizaDurumu.TekrarAcildi;
        ariza.PersonelId = null;
        ariza.CozulmeTarihi = null;
        ariza.CozumAciklamasi = null;
        ariza.GuncellemeTarihi = DateTime.UtcNow;

        _context.ArizaGecmisleri.Add(
            new ArizaGecmisi
            {
                ArizaId = ariza.Id,
                KullaniciId = kullaniciId,
                EskiDurum = ArizaDurumu.Cozuldu,
                YeniDurum = ArizaDurumu.TekrarAcildi,
                Aciklama = model.Aciklama.Trim()
            });

        var yoneticiIdleri = await _context.Kullanicilar
            .Where(x =>
                x.Rol == KullaniciRolu.Yonetici &&
                x.AktifMi &&
                x.HesapEtkinMi)
            .Select(x => x.Id)
            .ToListAsync();

        foreach (int yoneticiId in yoneticiIdleri)
        {
            _context.Bildirimler.Add(new Bildirim
            {
                KullaniciId = yoneticiId,
                ArizaId = ariza.Id,
                Baslik = "Ariza tekrar acildi",
                Mesaj =
                    $"{ariza.Baslik}: Ogrenci sorunun devam ettigini bildirdi.",
                Tur = BildirimTuru.Uyari,
                OkunduMu = false
            });
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true,
            "Ariza tekrar acildi ve yonetime bildirildi.");
    }

    // Yonetici tum degerlendirmeleri gorur
    public async Task<List<DegerlendirmeListeModel>>
        ListeleAsync()
    {
        return await _context.Degerlendirmeler
            .AsNoTracking()
            .OrderByDescending(x => x.OlusturmaTarihi)
            .Select(x => new DegerlendirmeListeModel(
                x.Id,
                x.ArizaId,
                x.Ariza.Baslik,
                x.Ogrenci.Ad + " " + x.Ogrenci.Soyad,
                x.Ariza.Oda.OdaNumarasi,
                x.Puan,
                x.Yorum,
                x.OlusturmaTarihi))
            .ToListAsync();
    }
}