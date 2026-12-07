namespace YurtDestek.Core.Entities;

public class Oda : BaseEntity
{
    public string OdaNumarasi { get; set; } = string.Empty;

    public string Blok { get; set; } = string.Empty;

    public int Kat { get; set; }

    public int Kapasite { get; set; }

    public bool AktifMi { get; set; } = true;

    public ICollection<Ogrenci> Ogrenciler { get; set; }
        = new List<Ogrenci>();

    public ICollection<Ariza> Arizalar { get; set; }
        = new List<Ariza>();
}