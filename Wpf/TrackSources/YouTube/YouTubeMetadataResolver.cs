using Ognia.Wpf.TrackSources;
using Ognia.Wpf.YouTube;

namespace Ognia.Wpf.TrackSources.YouTube;

public sealed class YouTubeMetadataResolver : ITrackMetadataResolver
{
    private readonly YouTubeUrlParser _parser = new();

    public string SourceName => "youtube";

    public bool CanHandle(string url)
        => _parser.CanHandle(url) && !_parser.IsPlaylistUrl(url);

    public async Task<TrackMetadata?> ResolveAsync(string url, CancellationToken ct = default)
    {
        var id = _parser.ExtractId(url);
        if (string.IsNullOrWhiteSpace(id)) return null;

        try
        {
            return await _parser.FetchMetadataAsync(id, ct);
        }
        catch
        {
            return null;
        }
    }
}