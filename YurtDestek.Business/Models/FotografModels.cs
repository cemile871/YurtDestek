namespace YurtDestek.Business.Models;

public record FotografListeModel(
    int Id,
    int ArizaId,
    string DosyaAdi,
    string DosyaTuru,
    long DosyaBoyutu,
    DateTime Tarih);

public record FotografKayitSonucu(
    bool Basarili,
    string Mesaj,
    int? FotografId = null);