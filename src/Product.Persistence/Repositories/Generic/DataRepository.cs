using System.Linq.Expressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Product.Domain.Contracts.Repositories;
using Product.Domain.Exceptions;
using Product.Domain.SeedWorks;
using Product.Persistence.Configurations.SqlServer;

namespace Product.Persistence.Repositories.Generic;

public class DataRepository<T>(DataContext dbContext) : IRepository<T>
    where T : class, IAggregateRoot
{
    private readonly DbSet<T> _dbSet = dbContext.Set<T>();

    public async Task<List<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public async Task<T?> GetByIdAsync(int id)
    {
        return await _dbSet.FindAsync(id);
    }

    public async Task<T?> GetByCriteriaAsync(Expression<Func<T, bool>> criteria)
    {
        return await _dbSet.FirstOrDefaultAsync(criteria);
    }

    public async Task<List<T>> GetListByCriteriaAsync(Expression<Func<T, bool>> criteria)
    {
        return await _dbSet.Where(criteria).ToListAsync();
    }

    public async Task AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
    }

    public async Task AddRangeAsync(IEnumerable<T> entities)
    {
        await _dbSet.AddRangeAsync(entities);
    }

    public void Remove(T item)
    {
        _dbSet.Remove(item);
    }

    public void RemoveRange(IEnumerable<T> entities)
    {
        _dbSet.RemoveRange(entities);
    }

    public void Update(T entity)
    {
        _dbSet.Update(entity);
    }

    public void UpdateRange(IEnumerable<T> entities)
    {
        _dbSet.UpdateRange(entities);
    }

    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken) > 0;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyException(exception);
        }
        // 2601 e 2627: violação de índice único e de unique constraint no SQL Server.
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new DuplicateRecordException(exception);
        }
    }

    public async Task BeginTransaction()
    {
        await dbContext.Database.BeginTransactionAsync();
    }

    public void RollbackTransaction()
    {
        dbContext.Database.RollbackTransaction();
    }

    public void CommitTransaction()
    {
        dbContext.Database.CommitTransaction();
    }
}