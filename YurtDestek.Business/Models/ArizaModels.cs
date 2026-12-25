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

public record ArizaSayfaModel(List<ArizaListeModel> Kayitlar, int Toplam, int Acik, int Cozulmus,
    int AcilAcik, int Gecikmis, int FiltreliToplam, int Sayfa,
    List<string> Kategoriler, List<string> Bloklar, List<string> Personeller);

public record OzetGrup(string Ad, int Sayi);
public record GunOzet(string Gun, int Yeni, int Cozulen);
public record OperasyonOzet(int Acik, int BugunYeni, int Acil, int Atanmamis, int Islemde, int Gecikmis, int BugunCozulen,
    List<GunOzet> Gunler, List<OzetGrup> Bloklar, List<OzetGrup> Kategoriler, List<OzetGrup> Personeller,
    List<ArizaListeModel> Kritik, List<ArizaListeModel> Son, List<ArizaListeModel> Tekrar);
