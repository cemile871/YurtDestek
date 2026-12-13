using YurtDestek.Core.Enums;

namespace YurtDestek.Business.Models;

public record ArizaKayitModel(
    string Baslik,
    string Aciklama,
    int KategoriId,
    Oncelik Oncelik = Oncelik.Normal);

public record ArizaListeModel(
    int Id,
    string Baslik,
    string Aciklama,
    string OgrenciAdSoyad,
    string OdaNumarasi,
    string Blok,
    int KategoriId,
    string Kategori,
    ArizaDurumu Durum,
    Oncelik Oncelik,
    string? PersonelAdSoyad,
    DateTime OlusturmaTarihi,
    DateTime? CozulmeTarihi,
    string? CozumAciklamasi);

public record ArizaGuncelleModel(
    string Baslik,
    string Aciklama,
    int KategoriId,
    Oncelik Oncelik);

public record ArizaKayitSonucu(
    bool Basarili,
    string Mesaj,
    int? ArizaId = null);