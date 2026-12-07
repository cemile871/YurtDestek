using YurtDestek.Core.Enums;

namespace YurtDestek.Core.Entities;

public class ArizaGecmisi : BaseEntity
{
    public int ArizaId { get; set; }

    public Ariza Ariza { get; set; } = null!;

    public int KullaniciId { get; set; }

    public Kullanici Kullanici { get; set; } = null!;

    public ArizaDurumu? EskiDurum { get; set; }

    public ArizaDurumu YeniDurum { get; set; }

    public string Aciklama { get; set; } = string.Empty;
}