using System.Text.Json;
using Refit;

namespace MojaMesara.UI.Authentication;

/// <summary>Turns an API Problem Details response into one line a user can read.</summary>
internal static class ApiErrorMessage
{
    internal const string Unreachable = "Server trenutno nije dostupan. Proveri internet vezu i pokušaj ponovo.";

    internal const string Fallback = "Nešto nije u redu. Pokušaj ponovo za trenutak.";

    internal static string From(ApiException exception)
    {
        if (string.IsNullOrWhiteSpace(exception.Content))
        {
            return Fallback;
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

        return Fallback;
    }
}
