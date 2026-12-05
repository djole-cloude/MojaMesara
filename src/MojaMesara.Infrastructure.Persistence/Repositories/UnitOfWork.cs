using Microsoft.EntityFrameworkCore;
using MojaMesara.Application.Abstractions;

namespace MojaMesara.Infrastructure.Persistence.Repositories;

internal sealed class UnitOfWork(MojaMesaraDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        // The execution strategy owns retries: on a transient failure it re-runs the whole block.
        var strategy = context.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(
            async ct =>
            {
                var transaction = await context.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
                await using (transaction.ConfigureAwait(false))
                {
                    await operation(ct).ConfigureAwait(false);
                    await transaction.CommitAsync(ct).ConfigureAwait(false);
                }
            },
            cancellationToken);
    }
}
