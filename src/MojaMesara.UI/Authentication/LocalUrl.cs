namespace MojaMesara.UI.Authentication;

/// <summary>Accepts only base-relative return URLs, so a crafted link cannot redirect off the site.</summary>
internal static class LocalUrl
{
    internal static string OrHome(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl)
            || returnUrl.StartsWith('/')
            || returnUrl.StartsWith('\\')
            || returnUrl.Contains("://", StringComparison.Ordinal)
            || returnUrl.Contains(':', StringComparison.Ordinal))
        {
            return "./";
        }

        return returnUrl;
    }
}
