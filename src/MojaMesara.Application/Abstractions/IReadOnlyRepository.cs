using System.Linq.Expressions;
using MojaMesara.Contracts.Common;

namespace MojaMesara.Application.Abstractions;

/// <summary>
/// Read access to one entity type. Every query runs in the database: filters, sorts and projections are
/// expressions the ORM translates to SQL (client evaluation is forbidden). Reads through this interface are
/// untracked; read a row you are going to change through <see cref="IRepository{T}"/>.
/// </summary>
/// <remarks>
/// Null contracts: array reads never return null; <c>*OrDefault</c> reads return null on no match;
/// <c>Single*</c> throws <see cref="InvalidOperationException"/> on more than one match (and
/// <c>SingleAsync</c> also on none).
/// </remarks>
public interface IReadOnlyRepository<T>
    where T : class
{
    /// <summary>The single match; throws on zero or more than one.</summary>
    Task<T> SingleAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);

    /// <summary>The single match, projected; throws on zero or more than one.</summary>
    Task<TDto> SingleAsync<TDto>(Expression<Func<T, bool>> where, Expression<Func<T, TDto>> selector, CancellationToken cancellationToken = default);

    /// <summary>Null on no match; throws on more than one.</summary>
    Task<T?> SingleOrDefaultAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);

    /// <summary>Projected; null on no match; throws on more than one.</summary>
    Task<TDto?> SingleOrDefaultAsync<TDto>(Expression<Func<T, bool>> where, Expression<Func<T, TDto>> selector, CancellationToken cancellationToken = default);

    /// <summary>Null on no match; otherwise the first row in database order.</summary>
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);

    /// <summary>Projected; null on no match.</summary>
    Task<TDto?> FirstOrDefaultAsync<TDto>(Expression<Func<T, bool>> where, Expression<Func<T, TDto>> selector, CancellationToken cancellationToken = default);

    /// <summary>Filtered and sorted entities; never null, empty on no match.</summary>
    Task<T[]> GetArrayAsync(
        Expression<Func<T, bool>>? where = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? sort = null,
        CancellationToken cancellationToken = default);

    /// <summary>Filtered, sorted and projected rows; never null, empty on no match.</summary>
    Task<TDto[]> GetArrayAsync<TDto>(
        Expression<Func<T, bool>> where,
        Expression<Func<T, TDto>> selector,
        Func<IQueryable<T>, IOrderedQueryable<T>>? sort = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// One page of projected rows plus the total count of rows matching <paramref name="filter"/>. Without
    /// <paramref name="page"/> the first page of <see cref="PageRequest.DefaultPageSize"/> rows is returned.
    /// Pass a <paramref name="sort"/>; paging an unsorted query gives no stable order.
    /// </summary>
    Task<PagedResult<TDto>> GetPagedArrayAsync<TDto>(
        Expression<Func<T, TDto>> selector,
        PageRequest? page = null,
        Expression<Func<T, bool>>? filter = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? sort = null,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);

    /// <summary>Smallest value; throws on an empty set unless <typeparamref name="TResult"/> is nullable.</summary>
    Task<TResult> MinAsync<TResult>(Expression<Func<T, TResult>> selector, Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);

    /// <summary>Largest value; throws on an empty set unless <typeparamref name="TResult"/> is nullable.</summary>
    Task<TResult> MaxAsync<TResult>(Expression<Func<T, TResult>> selector, Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);

    /// <summary>Sum; zero on an empty set.</summary>
    Task<decimal> SumAsync(Expression<Func<T, decimal>> selector, Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);

    /// <summary>Average; null on an empty set.</summary>
    Task<decimal?> AverageAsync(Expression<Func<T, decimal?>> selector, Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default);
}
