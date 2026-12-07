namespace YurtDestek.Core.Entities;

public abstract class Kisi : BaseEntity
{
    public string Ad { get; set; } = string.Empty;

    public string Soyad { get; set; } = string.Empty;

    public string Telefon { get; set; } = string.Empty;

    public string AdSoyad => $"{Ad} {Soyad}";

    public bool AktifMi { get; set; } = true;
}