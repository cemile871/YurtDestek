namespace YurtDestek.Core.Entities;

public class ArizaFotograf : BaseEntity
{
    public int ArizaId { get; set; }

    public Ariza Ariza { get; set; } = null!;

    public string DosyaAdi { get; set; } = string.Empty;

    public string DosyaYolu { get; set; } = string.Empty;

    public string DosyaTuru { get; set; } = string.Empty;

    public long DosyaBoyutu { get; set; }
}