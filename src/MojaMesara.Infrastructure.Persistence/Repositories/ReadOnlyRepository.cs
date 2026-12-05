using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MojaMesara.Application.Abstractions;
using MojaMesara.Contracts.Common;

namespace MojaMesara.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IReadOnlyRepository{T}"/>: untracked reads. Every member composes an
/// <see cref="IQueryable{T}"/> and materialises it once, so the whole query runs in the database.
/// </summary>
internal class ReadOnlyRepository<T>(MojaMesaraDbContext context) : IReadOnlyRepository<T>
    where T : class
{
    protected MojaMesaraDbContext Context { get; } = context;

    /// <summary>The query root: untracked here, tracked in <see cref="Repository{T}"/>.</summary>
    protected virtual IQueryable<T> Query => Context.Set<T>().AsNoTracking();

    public Task<T> SingleAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).SingleAsync(cancellationToken);

    public Task<TDto> SingleAsync<TDto>(Expression<Func<T, bool>> where, Expression<Func<T, TDto>> selector, CancellationToken cancellationToken = default) =>
        Query.Where(where).Select(selector).SingleAsync(cancellationToken);

    public Task<T?> SingleOrDefaultAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).SingleOrDefaultAsync(cancellationToken);

    public Task<TDto?> SingleOrDefaultAsync<TDto>(Expression<Func<T, bool>> where, Expression<Func<T, TDto>> selector, CancellationToken cancellationToken = default) =>
        Query.Where(where).Select(selector).SingleOrDefaultAsync(cancellationToken);

    public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).FirstOrDefaultAsync(cancellationToken);

    public Task<TDto?> FirstOrDefaultAsync<TDto>(Expression<Func<T, bool>> where, Expression<Func<T, TDto>> selector, CancellationToken cancellationToken = default) =>
        Query.Where(where).Select(selector).FirstOrDefaultAsync(cancellationToken);

    public Task<T[]> GetArrayAsync(
        Expression<Func<T, bool>>? where = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? sort = null,
        CancellationToken cancellationToken = default) =>
        Sorted(Filtered(where), sort).ToArrayAsync(cancellationToken);

    public Task<TDto[]> GetArrayAsync<TDto>(
        Expression<Func<T, bool>> where,
        Expression<Func<T, TDto>> selector,
        Func<IQueryable<T>, IOrderedQueryable<T>>? sort = null,
        CancellationToken cancellationToken = default) =>
        Sorted(Query.Where(where), sort).Select(selector).ToArrayAsync(cancellationToken);

    public async Task<PagedResult<TDto>> GetPagedArrayAsync<TDto>(
        Expression<Func<T, TDto>> selector,
        PageRequest? page = null,
        Expression<Func<T, bool>>? filter = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? sort = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selector);
        page ??= new PageRequest(1, PageRequest.DefaultPageSize);

        var filtered = Filtered(filter);
        var totalCount = await filtered.CountAsync(cancellationToken).ConfigureAwait(false);
        var items = await Sorted(filtered, sort)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(selector)
            .ToArrayAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResult<TDto>(items, page.Page, page.PageSize, totalCount);
    }

    public Task<int> CountAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).CountAsync(cancellationToken);

    public Task<bool> AnyAsync(Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).AnyAsync(cancellationToken);

    public Task<TResult> MinAsync<TResult>(Expression<Func<T, TResult>> selector, Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).MinAsync(selector, cancellationToken);

    public Task<TResult> MaxAsync<TResult>(Expression<Func<T, TResult>> selector, Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).MaxAsync(selector, cancellationToken);

    public Task<decimal> SumAsync(Expression<Func<T, decimal>> selector, Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).SumAsync(selector, cancellationToken);

    public Task<decimal?> AverageAsync(Expression<Func<T, decimal?>> selector, Expression<Func<T, bool>>? where = null, CancellationToken cancellationToken = default) =>
        Filtered(where).AverageAsync(selector, cancellationToken);

    private static IQueryable<T> Sorted(IQueryable<T> query, Func<IQueryable<T>, IOrderedQueryable<T>>? sort) =>
        sort is null ? query : sort(query);

    private IQueryable<T> Filtered(Expression<Func<T, bool>>? where) =>
        where is null ? Query : Query.Where(where);
}
