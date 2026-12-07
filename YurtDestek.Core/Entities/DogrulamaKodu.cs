using YurtDestek.Core.Enums;

namespace YurtDestek.Core.Entities;

public class DogrulamaKodu : BaseEntity
{
    public int KullaniciId { get; set; }

    public Kullanici Kullanici { get; set; } = null!;

    public string KodHash { get; set; } = string.Empty;

    public string Telefon { get; set; } = string.Empty;

    public DogrulamaAmaci Amac { get; set; }

    public DateTime SonGecerlilikTarihi { get; set; }

    public DateTime? KullanilmaTarihi { get; set; }

    public bool KullanildiMi { get; set; }

    public bool IptalEdildiMi { get; set; }

    public int DenemeSayisi { get; set; }

    public bool GecerliMi =>
        !KullanildiMi &&
        !IptalEdildiMi &&
        DenemeSayisi < 5 &&
        DateTime.UtcNow < SonGecerlilikTarihi;
}