using YurtDestek.Core.Enums;

namespace YurtDestek.Core.Entities;

public class Kullanici : BaseEntity
{
    public string KullaniciAdi { get; set; } = string.Empty;

    public string? SifreHash { get; set; }

    public KullaniciRolu Rol { get; set; }

    public bool HesapEtkinMi { get; set; }

    public bool AktifMi { get; set; } = true;

    public DateTime? SonGirisTarihi { get; set; }

    public Tema TemaTercihi { get; set; } = Tema.Acik;
}