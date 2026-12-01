namespace Ognia.Wpf.TrackSources.Spotify;

/// <summary>
/// Pure parser for open.spotify.com URLs. No network access.
/// Supports track and playlist URLs.
/// </summary>
public sealed class SpotifyUrlParser
{
    public string SourceName => "spotify";

    public bool CanHandle(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        return url.Contains("open.spotify.com", StringComparison.OrdinalIgnoreCase)
            || url.Contains("spotify.link", StringComparison.OrdinalIgnoreCase);
    }

    public bool IsPlaylistUrl(string url)
        => TryGetKindAndId(url, out var kind, out _) && kind == "playlist";

    public bool IsTrackUrl(string url)
        => TryGetKindAndId(url, out var kind, out _) && kind == "track";

    public string? ExtractTrackId(string url)
        => TryGetKindAndId(url, out var kind, out var id) && kind == "track" ? id : null;

    public string? ExtractPlaylistId(string url)
        => TryGetKindAndId(url, out var kind, out var id) && kind == "playlist" ? id : null;

    private static bool TryGetKindAndId(string url, out string kind, out string id)
    {
        kind = id = string.Empty;
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;

        var host = uri.Host.ToLowerInvariant();
        if (host is not ("open.spotify.com" or "play.spotify.com" or "spotify.link"))
            return false;

        // /track/{id} or /playlist/{id}, optionally with a locale prefix like /intl-de/track/{id}
        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < segments.Length - 1; i++)
        {
            var s = segments[i].ToLowerInvariant();
            if (s is "track" or "playlist")
            {
                kind = s;
                id = segments[i + 1];
                return !string.IsNullOrWhiteSpace(id);
            }
        }

        return false;
    }
}