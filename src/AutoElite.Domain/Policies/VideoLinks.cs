using System.Text.RegularExpressions;

namespace AutoElite.Domain.Policies;

/// <summary>
/// Turns a link to a video on YouTube, RuTube or VK Video into the address of its player, which a page may show in a frame.
/// Other links are opened as they are.
/// </summary>
public static partial class VideoLinks
{
    /// <summary>Gives the address of the player of a video, if the link is to a service the pages can show.</summary>
    /// <param name="url">The link to the video.</param>
    /// <returns>The address of the player, or <see langword="null"/> for another link.</returns>
    public static string? EmbedUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
            return null;

        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal))
            host = host[4..];

        if (host is "m.youtube.com")
            host = "youtube.com";

        return host switch
        {
            "youtube.com" => YouTube(uri),
            "youtu.be" => Id(uri.AbsolutePath.Trim('/')) is { } shortId ? $"https://www.youtube-nocookie.com/embed/{shortId}" : null,
            "rutube.ru" => RuTubePath().Match(uri.AbsolutePath) is { Success: true } rutube
                ? $"https://rutube.ru/play/embed/{rutube.Groups[1].Value}"
                : null,
            "vk.com" or "vkvideo.ru" or "vk.ru" => VkPath().Match(uri.AbsolutePath + uri.Query) is { Success: true } vk
                ? $"https://vk.com/video_ext.php?oid={vk.Groups[1].Value}&id={vk.Groups[2].Value}"
                : null,
            _ => null
        };
    }

    private static string? YouTube(Uri uri)
    {
        if (uri.AbsolutePath.StartsWith("/embed/", StringComparison.Ordinal) || uri.AbsolutePath.StartsWith("/shorts/", StringComparison.Ordinal)
            || uri.AbsolutePath.StartsWith("/live/", StringComparison.Ordinal))
        {
            return Id(uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1)) is { } pathId
                ? $"https://www.youtube-nocookie.com/embed/{pathId}"
                : null;
        }

        var query = uri.Query.TrimStart('?').Split('&')
            .Select(part => part.Split('=', 2))
            .FirstOrDefault(pair => pair.Length == 2 && pair[0] == "v");

        return query is not null && Id(query[1]) is { } id ? $"https://www.youtube-nocookie.com/embed/{id}" : null;
    }

    private static string? Id(string? value) => value is not null && YouTubeId().IsMatch(value) ? value : null;

    [GeneratedRegex("^[A-Za-z0-9_-]{6,20}$")]
    private static partial Regex YouTubeId();

    [GeneratedRegex("^/(?:video|play/embed|shorts)/([0-9a-f]{20,40})/?$")]
    private static partial Regex RuTubePath();

    [GeneratedRegex(@"video(-?\d+)_(\d+)")]
    private static partial Regex VkPath();
}
