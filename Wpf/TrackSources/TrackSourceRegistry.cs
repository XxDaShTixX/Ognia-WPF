using Ognia.Wpf.TrackSources;
using Ognia.Wpf.TrackSources.Spotify;
using Ognia.Wpf.TrackSources.YouTube;

/// <summary>
/// Central composition root for source resolvers. Adding a new source is a
/// one-line change to each collection here — no other file needs to know
/// the source exists.
///
/// <see cref="PlayableSources"/> is a defensive guard: a track whose
/// SourceName isn't in this set must never reach the library. Expand this
/// when a new source gains audio-download capability.
/// </summary>
public static class TrackSourceRegistry
{
    public static ITrackMetadataResolver[] MetadataResolvers { get; } =
    {
        new YouTubeMetadataResolver(),
        new SpotifyMetadataResolver(),
    };

    public static ITrackListMetadataResolver[] ListResolvers { get; } =
    {
        new YouTubeListMetadataResolver(),
        new SpotifyListMetadataResolver(),
    };

    public static IMetadataToPlayableResolver Bridge { get; } =
        new YouTubeSearchResolver();

    public static IReadOnlySet<string> PlayableSources { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "youtube" };

    public static ITrackMetadataResolver? FindSingleResolver(string url)
        => MetadataResolvers.FirstOrDefault(r => r.CanHandle(url));

    public static ITrackListMetadataResolver? FindListResolver(string url)
        => ListResolvers.FirstOrDefault(r => r.CanHandle(url));
}