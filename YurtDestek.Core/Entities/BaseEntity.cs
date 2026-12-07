namespace YurtDestek.Core.Entities;

public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime OlusturmaTarihi { get; set; }
        = DateTime.UtcNow;

    public DateTime? GuncellemeTarihi { get; set; }
}