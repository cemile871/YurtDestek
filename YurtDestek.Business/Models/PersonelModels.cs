namespace YurtDestek.Business.Models;

public record PersonelKayitModel(
    string Ad,
    string Soyad,
    string Telefon,
    string UzmanlikAlani,
    List<int> KategoriIdleri,
    bool MusaitMi = true);

public record PersonelListeModel(
    int Id,
    string Ad,
    string Soyad,
    string Telefon,
    string UzmanlikAlani,
    bool MusaitMi,
    bool AktifMi,
    List<int> KategoriIdleri,
    List<string> Kategoriler,
    int AktifGorevSayisi);

public record KategoriListeModel(
    int Id,
    string Ad,
    string Aciklama);

public record PersonelMusaitlikModel(
    bool MusaitMi);