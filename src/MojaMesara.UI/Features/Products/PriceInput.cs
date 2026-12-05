using System.Globalization;

namespace MojaMesara.UI.Features.Products;

/// <summary>
/// Reads the price a shop owner types. Accepts a decimal comma or a decimal point ("1290,50", "1290.50") and,
/// only next to a decimal separator of the other kind, thousands groups ("1.290,50", "1,290.50"). A lone
/// separator is always the decimal one, so "1.290" reads as a price with three decimals and is rejected rather
/// than guessed as 1290. The server re-checks every rule; this only gives the owner a readable message early.
/// </summary>
internal static class PriceInput
{
    internal const string Required = "Unesi cenu.";
    internal const string NotANumber = "Unesi cenu kao broj, npr. 1290 ili 1.290,50.";
    internal const string TooManyDecimals = "Cena može imati najviše dve decimale.";
    internal const string NotPositive = "Cena mora biti veća od nule.";
    internal const string TooHigh = "Cena može biti najviše 1.000.000 RSD.";

    private const decimal MaxPrice = 1_000_000m;
    private const int MaxIntegerDigits = 12;

    internal static bool TryParse(string? text, out decimal price, out string? error)
    {
        price = 0m;
        error = null;

        var compact = new string([.. (text ?? string.Empty).Where(c => !char.IsWhiteSpace(c))]);
        if (compact.Length == 0)
        {
            error = Required;
            return false;
        }

        var lastComma = compact.LastIndexOf(',');
        var lastDot = compact.LastIndexOf('.');
        char? decimalSeparator = (lastComma, lastDot) switch
        {
            ( < 0, < 0) => null,
            ( >= 0, < 0) => ',',
            ( < 0, >= 0) => '.',
            _ => lastComma > lastDot ? ',' : '.',
        };
        char? groupSeparator = lastComma >= 0 && lastDot >= 0 ? (decimalSeparator == ',' ? '.' : ',') : null;

        var integerPart = compact;
        var fraction = string.Empty;
        if (decimalSeparator is { } separator)
        {
            var at = compact.LastIndexOf(separator);
            if (compact.IndexOf(separator) != at)
            {
                error = NotANumber;
                return false;
            }

            integerPart = compact[..at];
            fraction = compact[(at + 1)..];
            if (fraction.Length == 0)
            {
                error = NotANumber;
                return false;
            }
        }

        if (groupSeparator is { } group)
        {
            var groups = integerPart.Split(group);
            if (groups[0].Length is < 1 or > 3 || groups.Skip(1).Any(g => g.Length != 3))
            {
                error = NotANumber;
                return false;
            }

            integerPart = string.Concat(groups);
        }

        if (integerPart.Length == 0 || !integerPart.All(char.IsAsciiDigit) || !fraction.All(char.IsAsciiDigit))
        {
            error = NotANumber;
            return false;
        }

        if (fraction.Length > 2)
        {
            error = TooManyDecimals;
            return false;
        }

        if (integerPart.TrimStart('0').Length > MaxIntegerDigits)
        {
            error = TooHigh;
            return false;
        }

        var value = decimal.Parse(fraction.Length == 0 ? integerPart : $"{integerPart}.{fraction}", NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        if (value <= 0m)
        {
            error = NotPositive;
            return false;
        }

        if (value > MaxPrice)
        {
            error = TooHigh;
            return false;
        }

        price = value;
        return true;
    }
}
