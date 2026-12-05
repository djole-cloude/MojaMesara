using System.Text.Json;
using Refit;

namespace MojaMesara.UI.Authentication;

/// <summary>Turns an API Problem Details response into one line a user can read.</summary>
internal static class ApiErrorMessage
{
    internal const string Unreachable = "Cannot reach the server. Check your connection and try again.";

    private const string Fallback = "Something went wrong. Please try again.";

    internal static string From(ApiException exception) => From(exception, Fallback);

    /// <summary>As <see cref="From(ApiException)"/>, with the caller's text when the response carries no message.</summary>
    internal static string From(ApiException exception, string fallback)
    {
        if (string.IsNullOrWhiteSpace(exception.Content))
        {
            return fallback;
        }

        try
        {
            using var document = JsonDocument.Parse(exception.Content);
            var root = document.RootElement;

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(property => property.Value.EnumerateArray())
                    .Select(message => message.GetString())
                    .Where(message => !string.IsNullOrWhiteSpace(message));
                var joined = string.Join(" ", messages);
                if (joined.Length > 0)
                {
                    return joined;
                }
            }

            if (root.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } text)
            {
                return text;
            }
        }
        catch (JsonException)
        {
            // Not Problem Details (a proxy error page, for example): fall through to the generic message.
        }

        return fallback;
    }
}
