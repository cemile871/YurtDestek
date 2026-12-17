namespace YurtDestek.Business.Models;

public record BenzerArizaSorguModel(
    string Baslik,
    string Aciklama);

public record BenzerArizaListeModel(
    int ArizaId,
    string Baslik,
    string Aciklama,
    string Kategori,
    double BenzerlikPuani,
    DateTime Tarih);