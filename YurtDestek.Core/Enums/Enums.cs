namespace YurtDestek.Core.Enums;

public enum KullaniciRolu
{
    Ogrenci = 1,
    Yonetici = 2,
    Personel = 3
}

public enum ArizaDurumu
{
    Bildirildi = 1,
    Inceleniyor = 2,
    PersonelAtandi = 3,
    Islemde = 4,
    Cozuldu = 5,
    Kapatildi = 6,
    TekrarAcildi = 7,
    IptalEdildi = 8
}

public enum Oncelik
{
    Dusuk = 1,
    Normal = 2,
    Yuksek = 3,
    Acil = 4
}

public enum DogrulamaAmaci
{
    HesapEtkinlestirme = 1,
    SifreSifirlama = 2
}

public enum BildirimTuru
{
    Bilgilendirme = 1,
    DurumDegisikligi = 2,
    ArizaCozuldu = 3,
    Uyari = 4
}

public enum Tema
{
    Acik = 1,
    Koyu = 2
}
