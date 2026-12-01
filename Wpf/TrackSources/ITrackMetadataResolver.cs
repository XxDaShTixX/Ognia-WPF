namespace Ognia.Wpf.TrackSources;

/// <summary>
/// Resolves a single-track source URL to <see cref="TrackMetadata"/>.
/// One implementation per source. Non-playable sources (e.g. Spotify)
/// are bridged to a playable source downstream.
/// </summary>
public interface ITrackMetadataResolver
{
    string SourceName { get; }
    bool CanHandle(string url);
    Task<TrackMetadata?> ResolveAsync(string url, CancellationToken ct = default);
}