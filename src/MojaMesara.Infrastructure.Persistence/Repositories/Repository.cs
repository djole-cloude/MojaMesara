using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using MojaMesara.Application.Abstractions;

namespace MojaMesara.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IRepository{T}"/>: tracked reads plus staged writes.</summary>
internal sealed class Repository<T>(MojaMesaraDbContext context) : ReadOnlyRepository<T>(context), IRepository<T>
    where T : class
{
    protected override IQueryable<T> Query => Context.Set<T>();

    public Task<T?> GetAsync(object key, CancellationToken cancellationToken = default) =>
        Context.Set<T>().FindAsync([key], cancellationToken).AsTask();

    public Task<T?> GetAsync(object[] keys, CancellationToken cancellationToken = default) =>
        Context.Set<T>().FindAsync(keys, cancellationToken).AsTask();

    public T Save(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var entry = Context.Entry(entity);
        if (entry.State != EntityState.Detached)
        {
            return entity;
        }

        // A client-generated key (such as a typed Guid id) is always set, so "key set" cannot tell a new
        // entity from a stored one: those are inserted. Only a set store-generated key means "stored".
        var hasStoreGeneratedKey = entry.Metadata.FindPrimaryKey()?.Properties.Any(p => p.ValueGenerated != ValueGenerated.Never) == true;
        if (hasStoreGeneratedKey && entry.IsKeySet)
        {
            Context.Update(entity);
        }
        else
        {
            Context.Add(entity);
        }

        return entity;
    }

    public IReadOnlyList<T> SaveRange(IEnumerable<T> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);
        return [.. entities.Select(Save)];
    }

    public async Task<T?> DeleteAsync(object key, CancellationToken cancellationToken = default)
    {
        var entity = await GetAsync(key, cancellationToken).ConfigureAwait(false);
        if (entity is not null)
        {
            Context.Remove(entity);
        }

        return entity;
    }

    public int DeleteRange(IEnumerable<T> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);

        var list = entities.ToList();
        Context.RemoveRange(list);
        return list.Count;
    }

    public Task<int> UpdateWhereAsync<TProperty>(
        Expression<Func<T, bool>> where,
        Expression<Func<T, TProperty>> propertySelector,
        TProperty value,
        CancellationToken cancellationToken = default) =>
        Context.Set<T>()
            .Where(where)
            .ExecuteUpdateAsync(setters => setters.SetProperty(propertySelector, value), cancellationToken);
}
