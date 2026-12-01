using YoutubeExplode;

namespace Ognia.Wpf.YouTube;

/// <summary>
/// Single shared <see cref="YoutubeClient"/> for all resolvers and downloaders.
/// Sharing the client avoids duplicating its internal HTTP state and rate-limit
/// bookkeeping across instances. YoutubeClient is thread-safe.
/// </summary>
public static class YouTubeClientProvider
{
    public static YoutubeClient Client { get; } = new();
}