namespace MojaMesara.Domain.Aggregates.Shops;

/// <summary>Postal address of a shop. Created only through <see cref="Create"/>, which validates every part.</summary>
public sealed record Address
{
    public const int StreetMaxLength = 200;
    public const int CityMaxLength = 100;
    public const int PostalCodeMaxLength = 20;

    private Address(string street, string city, string postalCode)
    {
        Street = street;
        City = city;
        PostalCode = postalCode;
    }

    public string Street { get; }

    public string City { get; }

    public string PostalCode { get; }

    public static Address Create(string? street, string? city, string? postalCode) =>
        new(
            Required(street, "Street", StreetMaxLength),
            Required(city, "City", CityMaxLength),
            Required(postalCode, "Postal code", PostalCodeMaxLength));

    /// <summary>
    /// The search key for a city: trimmed and upper-cased. The shop stores it next to the address, and the
    /// city filter normalises its input the same way, so the comparison is a plain equality in SQL.
    /// </summary>
    public static string NormalizeCity(string city)
    {
        ArgumentNullException.ThrowIfNull(city);
        return city.Trim().ToUpperInvariant();
    }

    private static string Required(string? value, string label, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new ArgumentException($"{label} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{label} must be at most {maxLength} characters.");
        }

        return trimmed;
    }
}
