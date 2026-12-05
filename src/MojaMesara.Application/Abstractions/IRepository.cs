using System.Linq.Expressions;

namespace MojaMesara.Application.Abstractions;

/// <summary>
/// Write access to one entity type. Every read inherited from <see cref="IReadOnlyRepository{T}"/> is
/// tracked here, so a row loaded through this interface and changed through its behaviour is written with
/// only the changed columns on <see cref="IUnitOfWork.SaveChangesAsync"/>.
/// </summary>
public interface IRepository<T> : IReadOnlyRepository<T>
    where T : class
{
    /// <summary>Tracked entity by primary key, or null; never throws for a missing row.</summary>
    Task<T?> GetAsync(object key, CancellationToken cancellationToken = default);

    /// <summary>Tracked entity by composite primary key, or null.</summary>
    Task<T?> GetAsync(object[] keys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stages an insert, or nothing for an entity this repository already tracks (its changes are saved on
    /// commit). A detached entity with a store-generated key that is already set is attached as modified.
    /// </summary>
    T Save(T entity);

    /// <summary><see cref="Save"/> for several entities.</summary>
    IReadOnlyList<T> SaveRange(IEnumerable<T> entities);

    /// <summary>Stages the delete of the row with this key; returns the entity, or null when there is none.</summary>
    Task<T?> DeleteAsync(object key, CancellationToken cancellationToken = default);

    /// <summary>Stages the delete of loaded entities; returns how many were staged.</summary>
    int DeleteRange(IEnumerable<T> entities);

    /// <summary>
    /// Runs one <c>UPDATE … SET column = value WHERE …</c> immediately, inside the current transaction and
    /// outside change tracking; <paramref name="propertySelector"/> names the column. For atomic claims: filter on the expected current state, and exactly one
    /// concurrent caller gets 1.
    /// </summary>
    Task<int> UpdateWhereAsync<TProperty>(
        Expression<Func<T, bool>> where,
        Expression<Func<T, TProperty>> propertySelector,
        TProperty value,
        CancellationToken cancellationToken = default);
}
