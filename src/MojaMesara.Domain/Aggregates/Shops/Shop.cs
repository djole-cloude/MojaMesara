using MojaMesara.Domain.Common;

namespace MojaMesara.Domain.Aggregates.Shops;

/// <summary>
/// A butcher shop's public profile. Belongs to exactly one shop-owner account (<see cref="OwnerUserId"/>);
/// only that owner may change it (invariant owner-only-writes). Instants are UTC (invariant business-time).
/// </summary>
public sealed class Shop : AggregateRoot<ShopId>
{
    public const int NameMaxLength = 200;
    public const int PhoneMaxLength = 50;
    public const int DescriptionMaxLength = 2000;

    private static readonly DayOfWeek[] WeekFromMonday =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    private readonly List<DailyOpeningHours> _openingHours = [];

    private Shop()
    {
    }

    /// <summary>The Identity user id of the shop owner. Set once at creation, from the current user only.</summary>
    public Guid OwnerUserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Address Address { get; private set; } = null!;

    /// <summary>Search key for the city filter, kept in step with <see cref="Address"/>.</summary>
    public string NormalizedCity { get; private set; } = string.Empty;

    public string? Phone { get; private set; }

    public string? Description { get; private set; }

    /// <summary>Always seven entries, one per weekday; a day without hours is closed.</summary>
    public IReadOnlyCollection<DailyOpeningHours> OpeningHours => _openingHours;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ChangedAt { get; private set; }

    public static Shop Create(
        Guid ownerUserId,
        string? name,
        Address address,
        string? phone,
        string? description,
        IEnumerable<DailyOpeningHours> openingHours,
        DateTimeOffset now)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new ArgumentException("A shop needs an owner.", nameof(ownerUserId));
        }

        EnsureUtc(now);

        var shop = new Shop
        {
            Id = ShopId.New(now),
            OwnerUserId = ownerUserId,
            CreatedAt = now,
        };
        shop._openingHours.AddRange(WeekFromMonday.Select(DailyOpeningHours.Closed));
        shop.ChangeProfile(name, address, phone, description, openingHours, now);
        return shop;
    }

    /// <summary>
    /// Restores persisted state without running invariants. For mappers, persistence and tests only; a new
    /// shop is always made through <see cref="Create"/>.
    /// </summary>
    public static Shop Rehydrate(Action<RehydrationBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new RehydrationBuilder();
        configure(builder);

        var shop = new Shop
        {
            Id = builder.Id,
            OwnerUserId = builder.OwnerUserId,
            Name = builder.Name,
            Address = builder.Address,
            NormalizedCity = Address.NormalizeCity(builder.Address.City),
            Phone = builder.Phone,
            Description = builder.Description,
            CreatedAt = builder.CreatedAt,
            ChangedAt = builder.ChangedAt,
        };
        shop._openingHours.AddRange(builder.OpeningHours);
        return shop;
    }

    /// <summary>Replaces the whole profile. Every part is validated before anything changes.</summary>
    public void ChangeProfile(
        string? name,
        Address address,
        string? phone,
        string? description,
        IEnumerable<DailyOpeningHours> openingHours,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(address);
        ArgumentNullException.ThrowIfNull(openingHours);
        EnsureUtc(now);

        var validName = Required(name, "Name", NameMaxLength);
        var validPhone = Optional(phone, "Phone", PhoneMaxLength);
        var validDescription = Optional(description, "Description", DescriptionMaxLength);
        var hoursByDay = ByDay(openingHours);

        Name = validName;
        Address = address;
        NormalizedCity = Address.NormalizeCity(address.City);
        Phone = validPhone;
        Description = validDescription;
        foreach (var day in _openingHours)
        {
            day.CopyTimesFrom(hoursByDay.TryGetValue(day.Day, out var given) ? given : DailyOpeningHours.Closed(day.Day));
        }

        ChangedAt = now;
    }

    private static Dictionary<DayOfWeek, DailyOpeningHours> ByDay(IEnumerable<DailyOpeningHours> openingHours)
    {
        var byDay = new Dictionary<DayOfWeek, DailyOpeningHours>();
        foreach (var hours in openingHours)
        {
            if (!byDay.TryAdd(hours.Day, hours))
            {
                throw new ArgumentException($"Opening hours list {hours.Day} more than once.");
            }
        }

        return byDay;
    }

    private static void EnsureUtc(DateTimeOffset now)
    {
        if (now.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Instants are stored in UTC (invariant business-time).", nameof(now));
        }
    }

    private static string Required(string? value, string label, int maxLength) =>
        Optional(value, label, maxLength) ?? throw new ArgumentException($"{label} is required.");

    private static string? Optional(string? value, string label, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{label} must be at most {maxLength} characters.");
        }

        return trimmed;
    }

    /// <summary>Persisted state for <see cref="Rehydrate"/>.</summary>
    public sealed class RehydrationBuilder
    {
        public ShopId Id { get; set; }

        public Guid OwnerUserId { get; set; }

        public string Name { get; set; } = string.Empty;

        public Address Address { get; set; } = Address.Create("-", "-", "-");

        public string? Phone { get; set; }

        public string? Description { get; set; }

        public IReadOnlyCollection<DailyOpeningHours> OpeningHours { get; set; } = [];

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset ChangedAt { get; set; }
    }
}
