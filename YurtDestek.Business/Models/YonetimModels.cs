namespace YurtDestek.Business.Models;

public record OdaKayitModel(
    string OdaNumarasi,
    string Blok,
    int Kat,
    int Kapasite);

public record OdaListeModel(
    int Id,
    string OdaNumarasi,
    string Blok,
    int Kat,
    int Kapasite,
    int KalanSayisi,
    int BosYatakSayisi,
    bool AktifMi);

public record OgrenciListeModel(
    int Id,
    string Ad,
    string Soyad,
    string OgrenciNumarasi,
    string Telefon,
    int OdaId,
    string OdaNumarasi,
    string Blok,
    bool AktifMi,
    bool HesapEtkinMi);

public record OgrenciGuncelleModel(
    string Ad,
    string Soyad,
    int OdaId);