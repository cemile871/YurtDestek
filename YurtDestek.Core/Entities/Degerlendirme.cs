namespace YurtDestek.Core.Entities;

public class Degerlendirme : BaseEntity
{
    private int _puan;

    public int ArizaId { get; set; }

    public Ariza Ariza { get; set; } = null!;

    public int OgrenciId { get; set; }

    public Ogrenci Ogrenci { get; set; } = null!;

    public int Puan
    {
        get => _puan;
        set
        {
            if (value < 1 || value > 5)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(Puan),
                    "Puan 1 ile 5 arasında olmalıdır.");
            }

            _puan = value;
        }
    }

    public string? Yorum { get; set; }
}