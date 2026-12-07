namespace YurtDestek.Core.Entities;

public class Personel : Kisi
{
    public string UzmanlikAlani { get; set; }
        = string.Empty;

    public bool MusaitMi { get; set; } = true;

    public ICollection<Ariza> Arizalar { get; set; }
        = new List<Ariza>();

    public ICollection<Kategori> UzmanlikKategorileri { get; set; }
        = new List<Kategori>();
}