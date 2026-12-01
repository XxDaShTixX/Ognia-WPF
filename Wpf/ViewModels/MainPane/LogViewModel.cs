using System.Collections.ObjectModel;
using Ognia.Wpf.Models.Logging;
using Ognia.Wpf.Services;

namespace Ognia.Wpf.ViewModels.MainPane;

public sealed class LogViewModel : ViewModelBase
{
    private readonly ILogService _logger = FileLogService.Instance;
    private string _levelFilter = "All";
    private DateTime? _fromDate;
    private DateTime? _toDate;
    private string _searchText = string.Empty;
    private bool _isLoading;

    public LogViewModel()
    {
        LevelOptions = new[] { "All", "Debug", "Info", "Warning", "Error", "Critical" };
        Entries = new ObservableCollection<LogEntry>();

        RefreshCommand = new RelayCommand(() => _ = LoadAsync());
        ClearCommand = new RelayCommand(() => _ = ClearAsync());
        OpenFolderCommand = new RelayCommand(_logger.OpenLogFolder);

        _ = LoadAsync();
    }

    public ObservableCollection<LogEntry> Entries { get; }
    public IReadOnlyList<string> LevelOptions { get; }

    public string LevelFilter
    {
        get => _levelFilter;
        set
        {
            if (!SetProperty(ref _levelFilter, value)) return;
            _ = LoadAsync();
        }
    }

    public DateTime? FromDate
    {
        get => _fromDate;
        set
        {
            if (!SetProperty(ref _fromDate, value)) return;
            _ = LoadAsync();
        }
    }

    public DateTime? ToDate
    {
        get => _toDate;
        set
        {
            if (!SetProperty(ref _toDate, value)) return;
            _ = LoadAsync();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (!SetProperty(ref _searchText, value)) return;
            _ = LoadAsync();
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand ClearCommand { get; }
    public RelayCommand OpenFolderCommand { get; }

    private async Task LoadAsync()
    {
        if (IsLoading) return;
        IsLoading = true;

        try
        {
            var level = Enum.TryParse<LogLevel>(LevelFilter, true, out var parsed)
                ? parsed
                : (LogLevel?)null;

            var from = FromDate?.Date;
            var to = ToDate?.Date.AddDays(1).AddTicks(-1);
            var entries = await _logger.ReadAsync(from, to, level, SearchText);

            Entries.Clear();
            foreach (var entry in entries)
                Entries.Add(entry);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task ClearAsync()
    {
        await _logger.ClearAsync();
        Entries.Clear();
        NotificationService.Instance.Info("Application logs cleared.");
    }
}
