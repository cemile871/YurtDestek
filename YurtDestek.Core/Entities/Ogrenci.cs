namespace YurtDestek.Core.Entities;

public class Ogrenci : Kisi
{
    public string OgrenciNumarasi { get; set; }
        = string.Empty;

    public int KullaniciId { get; set; }

    public Kullanici Kullanici { get; set; } = null!;

    public int OdaId { get; set; }

    // Oda içinde 1..Kapasite; eski kayıtlarda yönetici doğrulayana kadar null.
    public int? YatakNumarasi { get; set; }

    public Oda Oda { get; set; } = null!;

    public DateTime KayitTarihi { get; set; }
        = DateTime.UtcNow;

    public DateTime? AyrilisTarihi { get; set; }

    public ICollection<Ariza> Arizalar { get; set; }
        = new List<Ariza>();
}
