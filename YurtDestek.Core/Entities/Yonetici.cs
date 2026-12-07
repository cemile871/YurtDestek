namespace YurtDestek.Core.Entities;

public class Yonetici : Kisi
{
    public int KullaniciId { get; set; }

    public Kullanici Kullanici { get; set; } = null!;

    public string Unvan { get; set; } = string.Empty;
}