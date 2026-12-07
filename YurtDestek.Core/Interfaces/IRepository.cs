using YurtDestek.Core.Entities;

namespace YurtDestek.Core.Interfaces;

public interface IRepository<T> where T : BaseEntity
{
    Task<List<T>> TumunuGetirAsync();

    Task<T?> IdIleGetirAsync(int id);

    Task EkleAsync(T entity);

    Task GuncelleAsync(T entity);

    Task SilAsync(T entity);
}