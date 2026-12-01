using Ognia.Wpf.TrackSources;
using Ognia.Wpf.YouTube;
using YoutubeExplode.Search;

namespace Ognia.Wpf.TrackSources.YouTube;

public sealed class YouTubeSearchResolver : IMetadataToPlayableResolver
{
    private const int MaxCandidates = 5;
    private static readonly TimeSpan DurationTolerance = TimeSpan.FromSeconds(15);

    public async Task<(TrackMetadata? Data, string? Error)> ResolveAsync(
        TrackMetadata unresolved, CancellationToken ct = default)
    {
        var query = $"{unresolved.Artist} {unresolved.Name}".Trim();
        if (query.Length == 0)
            return (null, "Cannot search: missing track name and artist.");

        try
        {
            var candidates = new List<VideoSearchResult>(MaxCandidates);
            await foreach (var result in YouTubeClientProvider.Client.Search.GetResultsAsync(query, ct))
            {
                if (result is VideoSearchResult v && !string.IsNullOrWhiteSpace(v.Id.Value))
                {
                    candidates.Add(v);
                    if (candidates.Count >= MaxCandidates) break;
                }
            }

            if (candidates.Count == 0)
                return (null, $"No YouTube match for '{unresolved.Artist} — {unresolved.Name}'.");

            var best = PickBest(candidates, unresolved.Duration);

            return (new TrackMetadata
            {
                SourceName = "youtube",
                SourceId = best.Id.Value,
                Name = best.Title,
                Artist = best.Author.ChannelTitle,
                Duration = best.Duration ?? unresolved.Duration,
                ThumbnailUrl = best.Thumbnails
                    .OrderByDescending(t => t.Resolution.Width)
                    .Select(t => t.Url)
                    .FirstOrDefault() ?? string.Empty
            }, null);
        }
        catch (Exception ex)
        {
            return (null, $"YouTube search failed: {ex.Message}");
        }
    }

    private static VideoSearchResult PickBest(
        IReadOnlyList<VideoSearchResult> candidates, TimeSpan targetDuration)
    {
        if (targetDuration <= TimeSpan.Zero) return candidates[0];

        var withinTolerance = candidates
            .Where(c => c.Duration.HasValue &&
                        (c.Duration.Value - targetDuration).Duration() <= DurationTolerance)
            .OrderBy(c => (c.Duration!.Value - targetDuration).Duration())
            .FirstOrDefault();

        return withinTolerance ?? candidates[0];
    }
}