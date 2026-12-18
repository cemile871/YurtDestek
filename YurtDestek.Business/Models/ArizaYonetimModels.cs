using YurtDestek.Core.Enums;

namespace YurtDestek.Business.Models;

public record PersonelAtamaModel(
    int PersonelId);

public record ArizaDurumModel(
    ArizaDurumu Durum,
    string? Aciklama = null);

public record PersonelOneriModel(
    int Id,
    string AdSoyad,
    string UzmanlikAlani,
    int AktifGorevSayisi);

public record ArizaGecmisModel(
    int Id,
    ArizaDurumu? EskiDurum,
    ArizaDurumu YeniDurum,
    string Aciklama,
    DateTime Tarih);

public record BildirimListeModel(
    int Id,
    int? ArizaId,
    string Baslik,
    string Mesaj,
    BildirimTuru Tur,
    bool OkunduMu,
    DateTime Tarih);