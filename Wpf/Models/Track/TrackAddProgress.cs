namespace Ognia.Wpf.Models.Track;

public sealed class TrackAddProgress
{
    public TrackResponse? Track { get; init; }
    public int Current { get; init; }
    public int Total { get; init; }
    public string Message { get; init; } = string.Empty;
}
