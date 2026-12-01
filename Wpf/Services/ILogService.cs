using Ognia.Wpf.Models.Logging;

namespace Ognia.Wpf.Services;

public interface ILogService
{
    void Log(LogLevel level, string message, string? source = null, Exception? exception = null);

    void Debug(string message, string? source = null);
    void Info(string message, string? source = null);
    void Warning(string message, string? source = null);
    void Error(string message, Exception? exception = null, string? source = null);
    void Critical(string message, Exception? exception = null, string? source = null);

    Task<IReadOnlyList<LogEntry>> ReadAsync(
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        LogLevel? level = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
    string LogFolder { get; }
    void OpenLogFolder();
}
