namespace Ognia.Wpf.TrackSources;

/// <summary>
/// Transient metadata shape used during track resolution. <see cref="SourceName"/>
/// + <see cref="SourceId"/> refer to the source that produced this record — which
/// may be a non-playable source (e.g. Spotify). The bridge
/// (<see cref="IMetadataToPlayableResolver"/>) replaces those with a playable source
/// before the record reaches the library. Nothing here is persisted.
/// </summary>
public sealed class TrackMetadata
{
    public string SourceName { get; init; } = string.Empty;
    public string SourceId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Artist { get; init; } = string.Empty;
    public TimeSpan Duration { get; init; }
    public string ThumbnailUrl { get; init; } = string.Empty;
}