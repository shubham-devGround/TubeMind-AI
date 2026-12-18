using System.Text.RegularExpressions;

namespace TubeMind.Api.Helpers;

public static class YouTubeUrlParser
{
    private static readonly Regex IdPattern = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);

    public static bool TryGetVideoId(string? input, out string videoId)
    {
        videoId = string.Empty;
        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return false;
        }

        var host = uri.Host.ToLowerInvariant();
        string? candidate = null;

        if (host == "youtu.be")
        {
            candidate = uri.AbsolutePath.Trim('/').Split('/')[0];
        }
        else if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com")
        {
            if (uri.AbsolutePath.StartsWith("/shorts/", StringComparison.OrdinalIgnoreCase) ||
                uri.AbsolutePath.StartsWith("/live/", StringComparison.OrdinalIgnoreCase))
            {
                candidate = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1);
            }
            else
            {
                candidate = uri.Query.TrimStart('?').Split('&')
                    .Select(item => item.Split('=', 2))
                    .Where(parts => parts.Length == 2 && parts[0] == "v")
                    .Select(parts => Uri.UnescapeDataString(parts[1]))
                    .FirstOrDefault();
            }
        }

        if (candidate is null || !IdPattern.IsMatch(candidate)) return false;
        videoId = candidate;
        return true;
    }
}
