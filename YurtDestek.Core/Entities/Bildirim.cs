using YurtDestek.Core.Enums;

namespace YurtDestek.Core.Entities;

public class Bildirim : BaseEntity
{
    public int KullaniciId { get; set; }

    public Kullanici Kullanici { get; set; } = null!;

    public int? ArizaId { get; set; }

    public Ariza? Ariza { get; set; }

    public string Baslik { get; set; } = string.Empty;

    public string Mesaj { get; set; } = string.Empty;

    public BildirimTuru Tur { get; set; }

    public bool OkunduMu { get; set; }

    public DateTime? OkunmaTarihi { get; set; }
}