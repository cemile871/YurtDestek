namespace YurtDestek.Business.Models;

public record DegerlendirmeKayitModel(
    int Puan,
    string? Yorum);

public record ArizaTekrarAcModel(
    string Aciklama);

public record DegerlendirmeListeModel(
    int Id,
    int ArizaId,
    string ArizaBasligi,
    string OgrenciAdSoyad,
    string OdaNumarasi,
    int Puan,
    string? Yorum,
    DateTime Tarih);