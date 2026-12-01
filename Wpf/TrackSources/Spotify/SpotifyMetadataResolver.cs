using Ognia.Wpf.TrackSources;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Ognia.Wpf.TrackSources.Spotify;

public sealed class SpotifyMetadataResolver : ITrackMetadataResolver
{
    private static readonly HttpClient Http = CreateHttp();
    private readonly SpotifyUrlParser _parser = new();

    public string SourceName => "spotify";

    public bool CanHandle(string url)
        => _parser.CanHandle(url) && _parser.IsTrackUrl(url);

    public async Task<TrackMetadata?> ResolveAsync(string url, CancellationToken ct = default)
    {
        var trackId = _parser.ExtractTrackId(url);
        if (string.IsNullOrWhiteSpace(trackId)) return null;

        var (trackName, artist, thumbnail) = await GetTrackInfoAsync(url, ct);
        if (string.IsNullOrWhiteSpace(trackName)) return null;

        return new TrackMetadata
        {
            SourceName = SourceName,
            SourceId = trackId,
            Name = trackName,
            Artist = artist ?? string.Empty,
            Duration = TimeSpan.Zero, // Spotify oEmbed/HTML doesn't expose duration
            ThumbnailUrl = thumbnail ?? string.Empty
        };
    }

    private static async Task<(string? Track, string? Artist, string? Thumbnail)> GetTrackInfoAsync(
        string spotifyUrl, CancellationToken ct)
    {
        // 1. oEmbed — no auth.
        try
        {
            var oembedUrl = $"https://open.spotify.com/oembed?url={Uri.EscapeDataString(spotifyUrl)}";
            var oembed = await Http.GetFromJsonAsync<OEmbedResponse>(oembedUrl, ct);

            if (oembed is not null && !string.IsNullOrWhiteSpace(oembed.Title))
            {
                // oEmbed titles often end with " - song and lyrics by Artist"
                var cleanTitle = Regex.Replace(
                    oembed.Title, @"\s*-\s*song and lyrics by.*$", "",
                    RegexOptions.IgnoreCase).Trim();

                var (track, artist) = SplitTrackAndArtist(cleanTitle);

                if (!string.IsNullOrWhiteSpace(track) && !string.IsNullOrWhiteSpace(artist))
                    return (track, artist, oembed.ThumbnailUrl);
            }
        }
        catch { }

        // 2. HTML fallback — Open Graph meta tags.
        try
        {
            var html = await Http.GetStringAsync(spotifyUrl, ct);
            var ogTitle = ExtractMetaContent(html, "og:title");
            var ogDescription = ExtractMetaContent(html, "og:description");
            var ogImage = ExtractMetaContent(html, "og:image");

            var fallbackArtist = string.IsNullOrWhiteSpace(ogDescription)
                ? null
                : ogDescription.Split('·')[0].Trim();

            if (string.IsNullOrWhiteSpace(fallbackArtist) && !string.IsNullOrWhiteSpace(ogTitle))
            {
                var (track, artist) = SplitTrackAndArtist(ogTitle);
                return (track ?? ogTitle, artist, ogImage);
            }

            return (ogTitle, fallbackArtist, ogImage);
        }
        catch { }

        return (null, null, null);
    }

    private static (string? Track, string? Artist) SplitTrackAndArtist(string raw)
    {
        var match = Regex.Match(
            raw,
            @"^(?<track>.+?)\s+(?:-|\u2013|\u2014|by)\s+(?<artist>.+)$",
            RegexOptions.IgnoreCase);

        if (match.Success)
            return (match.Groups["track"].Value.Trim(), match.Groups["artist"].Value.Trim());

        return (raw.Trim(), null);
    }

    private static string? ExtractMetaContent(string html, string propertyName)
    {
        var match = Regex.Match(
            html,
            $@"<meta\s+(?:property|name)=[""']{Regex.Escape(propertyName)}[""']\s+content=[""'](?<val>[^""']*)[""']",
            RegexOptions.IgnoreCase);

        return match.Success ? System.Net.WebUtility.HtmlDecode(match.Groups["val"].Value) : null;
    }

    private static HttpClient CreateHttp()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        return http;
    }

    private sealed record OEmbedResponse(
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl);
}