using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ognia.Wpf.Configuration;
using Ognia.Wpf.Models.Logging;

namespace Ognia.Wpf.Services;

public sealed class FileLogService : ILogService
{
    public static FileLogService Instance { get; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly SemaphoreSlim _writeLock = new(1, 1);

    private FileLogService()
    {
    }

    public string LogFolder => AppPaths.LogsFolder;

    public void Debug(string message, string? source = null)
        => Log(LogLevel.Debug, message, source);

    public void Info(string message, string? source = null)
        => Log(LogLevel.Info, message, source);

    public void Warning(string message, string? source = null)
        => Log(LogLevel.Warning, message, source);

    public void Error(string message, Exception? exception = null, string? source = null)
        => Log(LogLevel.Error, message, source, exception);

    public void Critical(string message, Exception? exception = null, string? source = null)
        => Log(LogLevel.Critical, message, source, exception);

    public void Log(LogLevel level, string message, string? source = null, Exception? exception = null)
    {
        var entry = new LogEntry
        {
            Timestamp = DateTimeOffset.UtcNow,
            Level = level,
            Source = string.IsNullOrWhiteSpace(source) ? "Application" : source,
            Message = message,
            Exception = exception?.ToString()
        };

        try
        {
            Directory.CreateDirectory(LogFolder);
            var path = GetLogPath(entry.Timestamp);
            var line = JsonSerializer.Serialize(entry, JsonOptions) + Environment.NewLine;

            _writeLock.Wait();
            try
            {
                File.AppendAllText(path, line);
            }
            finally
            {
                _writeLock.Release();
            }
        }
        catch
        {
        }
    }

    public async Task<IReadOnlyList<LogEntry>> ReadAsync(
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        LogLevel? level = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var entries = new List<LogEntry>();

        try
        {
            if (!Directory.Exists(LogFolder)) return entries;

            foreach (var path in Directory.EnumerateFiles(LogFolder, "ognia-*.log"))
            {
                cancellationToken.ThrowIfCancellationRequested();

                foreach (var line in await File.ReadAllLinesAsync(path, cancellationToken))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    try
                    {
                        var entry = JsonSerializer.Deserialize<LogEntry>(line, JsonOptions);
                        if (entry == null) continue;
                        if (from.HasValue && entry.Timestamp < from.Value) continue;
                        if (to.HasValue && entry.Timestamp > to.Value) continue;
                        if (level.HasValue && entry.Level != level.Value) continue;
                        if (!string.IsNullOrWhiteSpace(search)
                            && !entry.Message.Contains(search, StringComparison.OrdinalIgnoreCase)
                            && !entry.Source.Contains(search, StringComparison.OrdinalIgnoreCase)
                            && !(entry.Exception?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
                            continue;

                        entries.Add(entry);
                    }
                    catch
                    {
                    }
                }
            }
        }
        catch
        {
        }

        return entries
            .OrderByDescending(entry => entry.Timestamp)
            .ToList();
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(LogFolder);
            await _writeLock.WaitAsync(cancellationToken);
            try
            {
                foreach (var path in Directory.EnumerateFiles(LogFolder, "ognia-*.log"))
                    File.Delete(path);
            }
            finally
            {
                _writeLock.Release();
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
        }
    }

    public void OpenLogFolder()
    {
        try
        {
            Directory.CreateDirectory(LogFolder);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{LogFolder}\"",
                UseShellExecute = true
            });
        }
        catch
        {
        }
    }

    private static string GetLogPath(DateTimeOffset timestamp)
        => Path.Combine(AppPaths.LogsFolder, $"ognia-{timestamp:yyyy-MM-dd}.log");
}
