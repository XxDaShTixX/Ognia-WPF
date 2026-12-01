namespace Ognia.Wpf.TrackSources;

/// <summary>
/// Converts a metadata record from a non-playable source (e.g. Spotify)
/// into a record whose SourceName is playable (e.g. YouTube), by searching.
/// Returns (Data, Error) matching the codebase's tuple style:
///   Data non-null  → success
///   Data null      → skipped; Error describes why (surfaced to the user)
/// </summary>
public interface IMetadataToPlayableResolver
{
    Task<(TrackMetadata? Data, string? Error)> ResolveAsync(
        TrackMetadata unresolved, CancellationToken ct = default);
}