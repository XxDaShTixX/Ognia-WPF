using Ognia.Wpf.YouTube;

namespace Ognia.Wpf.TrackSources.YouTube;

public sealed class YouTubeListMetadataResolver : ITrackListMetadataResolver
{
    private readonly YouTubeUrlParser _parser = new();

    public string SourceName => "youtube";

    public bool CanHandle(string url)
        => _parser.CanHandle(url) && _parser.IsPlaylistUrl(url);

    public async Task<IReadOnlyList<TrackMetadata>> ResolveAsync(
        string url, CancellationToken ct = default)
    {
        var playlistId = _parser.ExtractPlaylistId(url);
        if (string.IsNullOrWhiteSpace(playlistId))
            return Array.Empty<TrackMetadata>();

        var results = new List<TrackMetadata>();

        await foreach (var video in YouTubeClientProvider.Client.Playlists.GetVideosAsync(playlistId, ct))
        {
            if (string.IsNullOrWhiteSpace(video.Id)) continue;

            results.Add(new TrackMetadata
            {
                SourceName = SourceName,
                SourceId = video.Id,
                Name = video.Title,
                Artist = video.Author.ChannelTitle,
                Duration = video.Duration ?? TimeSpan.Zero,
                ThumbnailUrl = video.Thumbnails
                    .OrderByDescending(t => t.Resolution.Width)
                    .Select(t => t.Url)
                    .FirstOrDefault() ?? string.Empty
            });
        }

        return results;
    }
}