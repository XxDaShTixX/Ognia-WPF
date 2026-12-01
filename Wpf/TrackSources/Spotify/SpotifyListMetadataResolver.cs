using Ognia.Wpf.TrackSources;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ognia.Wpf.TrackSources.Spotify;

/// <summary>
/// Resolves a Spotify playlist URL to track metadata by scraping the public
/// embed page's __NEXT_DATA__ JSON blob. No auth required. Fragile (depends on
/// Spotify's current page structure) — if it stops working, the tracks we
/// couldn't extract are silently skipped, and the caller surfaces the count.
/// </summary>
public sealed class SpotifyListMetadataResolver : ITrackListMetadataResolver
{
    private static readonly HttpClient Http = CreateHttp();
    private readonly SpotifyUrlParser _parser = new();

    public string SourceName => "spotify";

    public bool CanHandle(string url)
        => _parser.CanHandle(url) && _parser.IsPlaylistUrl(url);

    public async Task<IReadOnlyList<TrackMetadata>> ResolveAsync(
        string url, CancellationToken ct = default)
    {
        var playlistId = _parser.ExtractPlaylistId(url);
        if (string.IsNullOrWhiteSpace(playlistId))
            return Array.Empty<TrackMetadata>();

        try
        {
            var embedUrl = $"https://open.spotify.com/embed/playlist/{playlistId}";
            var html = await Http.GetStringAsync(embedUrl, ct);

            var json = ExtractNextDataJson(html);
            if (json == null) return Array.Empty<TrackMetadata>();

            return ParseTrackList(json, playlistId);
        }
        catch
        {
            return Array.Empty<TrackMetadata>();
        }
    }

    private static string? ExtractNextDataJson(string html)
    {
        var match = Regex.Match(
            html,
            @"<script\s+id=[""']__NEXT_DATA__[""']\s+type=[""']application/json[""']\s*>(?<json>.+?)</script>",
            RegexOptions.Singleline);

        return match.Success ? match.Groups["json"].Value : null;
    }

    private static IReadOnlyList<TrackMetadata> ParseTrackList(string json, string playlistId)
    {
        var results = new List<TrackMetadata>();

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("props", out var props)) return results;
            if (!props.TryGetProperty("pageProps", out var pageProps)) return results;
            if (!pageProps.TryGetProperty("state", out var state)) return results;
            if (!state.TryGetProperty("data", out var data)) return results;
            if (!data.TryGetProperty("entity", out var entity)) return results;
            if (!entity.TryGetProperty("trackList", out var trackList)) return results;

            foreach (var t in trackList.EnumerateArray())
            {
                var title = t.TryGetProperty("title", out var titleEl) ? titleEl.GetString() : null;
                var subtitle = t.TryGetProperty("subtitle", out var subEl) ? subEl.GetString() : null;
                var uri = t.TryGetProperty("uri", out var uriEl) ? uriEl.GetString() : null;

                if (string.IsNullOrWhiteSpace(title)) continue;

                var sourceId = ExtractTrackIdFromUri(uri) ?? $"{playlistId}-{results.Count}";

                results.Add(new TrackMetadata
                {
                    SourceName = "spotify",
                    SourceId = sourceId,
                    Name = title,
                    Artist = subtitle ?? string.Empty,
                    Duration = TimeSpan.Zero,
                    ThumbnailUrl = string.Empty
                });
            }
        }
        catch { }

        return results;
    }

    private static string? ExtractTrackIdFromUri(string? uri)
    {
        if (string.IsNullOrWhiteSpace(uri)) return null;
        var parts = uri.Split(':');
        return parts.Length == 3 && parts[0] == "spotify" && parts[1] == "track"
            ? parts[2]
            : null;
    }

    private static HttpClient CreateHttp()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        return http;
    }
}