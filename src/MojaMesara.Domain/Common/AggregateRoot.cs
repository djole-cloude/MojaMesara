namespace MojaMesara.Domain.Common;

/// <summary>
/// The only kind of type a write handler loads, changes through intent methods and saves. Domain events
/// are added here once a real consumer needs one.
/// </summary>
public abstract class AggregateRoot<TId>
    where TId : struct
{
    public TId Id { get; protected set; }
}
