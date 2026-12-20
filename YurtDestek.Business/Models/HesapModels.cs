using YurtDestek.Core.Enums;

namespace YurtDestek.Business.Models;

public record OgrenciKayitModel(
    string Ad,
    string Soyad,
    string OgrenciNumarasi,
    string Telefon,
    int OdaId,
    int? YatakNumarasi = null);

public record GirisModel(
    string KullaniciAdi,
    string Sifre);

public record KodTalepModel(
    string KullaniciAdi,
    DogrulamaAmaci Amac);

public record SifreBelirlemeModel(
    string KullaniciAdi,
    string Kod,
    string YeniSifre);

public record IslemSonucu(
    bool Basarili,
    string Mesaj);

public record GirisSonucu(
    bool Basarili,
    string Mesaj,
    int? KullaniciId = null,
    string? AdSoyad = null,
    KullaniciRolu? Rol = null);
