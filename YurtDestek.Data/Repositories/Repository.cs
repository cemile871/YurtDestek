using Microsoft.EntityFrameworkCore;
using YurtDestek.Core.Entities;
using YurtDestek.Core.Interfaces;
using YurtDestek.Data.Context;

namespace YurtDestek.Data.Repositories;

public class Repository<T> : IRepository<T>
    where T : BaseEntity
{
    protected readonly YurtDestekDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(YurtDestekDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<List<T>> TumunuGetirAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public async Task<T?> IdIleGetirAsync(int id)
    {
        return await _dbSet
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task EkleAsync(T entity)
    {
        entity.OlusturmaTarihi = DateTime.UtcNow;

        await _dbSet.AddAsync(entity);
        await _context.SaveChangesAsync();
    }

    public async Task GuncelleAsync(T entity)
    {
        entity.GuncellemeTarihi = DateTime.UtcNow;

        _dbSet.Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task SilAsync(T entity)
    {
        if (entity is Ariza ariza)
        {
            ariza.SilindiMi = true;
            ariza.GuncellemeTarihi = DateTime.UtcNow;

            _dbSet.Update(entity);
        }
        else
        {
            _dbSet.Remove(entity);
        }

        await _context.SaveChangesAsync();
    }
}