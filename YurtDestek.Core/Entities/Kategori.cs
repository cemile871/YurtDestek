namespace YurtDestek.Core.Entities;

public class Kategori : BaseEntity
{
    public string Ad { get; set; } = string.Empty;

    public string Aciklama { get; set; } = string.Empty;

    public bool AktifMi { get; set; } = true;

    public ICollection<Ariza> Arizalar { get; set; }
        = new List<Ariza>();

    public ICollection<Personel> Personeller { get; set; }
        = new List<Personel>();
}