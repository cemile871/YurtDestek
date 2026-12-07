using YurtDestek.Core.Enums;

namespace YurtDestek.Core.Entities;

public class Ariza : BaseEntity
{
    public string Baslik { get; set; } = string.Empty;

    public string Aciklama { get; set; } = string.Empty;

    public ArizaDurumu Durum { get; set; }
        = ArizaDurumu.Bildirildi;

    public Oncelik Oncelik { get; set; }
        = Oncelik.Normal;

    public int OgrenciId { get; set; }

    public Ogrenci Ogrenci { get; set; } = null!;

    public int OdaId { get; set; }

    public Oda Oda { get; set; } = null!;

    public int KategoriId { get; set; }

    public Kategori Kategori { get; set; } = null!;

    public int? PersonelId { get; set; }

    public Personel? Personel { get; set; }

    public DateTime? CozulmeTarihi { get; set; }

    public string? CozumAciklamasi { get; set; }

    public int? YapayZekaKategoriId { get; set; }

    public float? YapayZekaGuvenPuani { get; set; }

    public Oncelik? YapayZekaOncelikOnerisi { get; set; }

    public bool SilindiMi { get; set; }

    public ICollection<ArizaFotograf> Fotograflar { get; set; }
        = new List<ArizaFotograf>();

    public ICollection<ArizaGecmisi> IslemGecmisi { get; set; }
        = new List<ArizaGecmisi>();

    public Degerlendirme? Degerlendirme { get; set; }
}