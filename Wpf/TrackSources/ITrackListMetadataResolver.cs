namespace Ognia.Wpf.TrackSources;

/// <summary>
/// Resolves a playlist-style source URL to a list of <see cref="TrackMetadata"/>.
/// </summary>
public interface ITrackListMetadataResolver
{
    string SourceName { get; }
    bool CanHandle(string url);
    Task<IReadOnlyList<TrackMetadata>> ResolveAsync(string url, CancellationToken ct = default);
}