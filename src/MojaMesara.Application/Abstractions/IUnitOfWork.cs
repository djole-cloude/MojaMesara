namespace MojaMesara.Application.Abstractions;

/// <summary>Commits the changes staged through the repositories. One command, one commit.</summary>
public interface IUnitOfWork
{
    /// <summary>Writes every staged change in one transaction; returns the number of rows written.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <paramref name="operation"/> all-or-nothing in one database transaction, inside the provider's
    /// execution strategy. Never wrap it in a retry loop of your own.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
}
