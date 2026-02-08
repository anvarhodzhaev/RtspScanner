using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using RtspScanner.Models;
using RtspScanner.Services;

namespace RtspScanner.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ScanOrchestrator _orchestrator;
    private readonly ResultsManager _resultsManager;
    private CancellationTokenSource? _scanCts;
    private ScanResult? _lastResult;

    [ObservableProperty] private bool _isScanning;
    [ObservableProperty] private double _progressPercent;
    [ObservableProperty] private string _statusText = "Готов к сканированию";
    [ObservableProperty] private int _scannedCount;
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _openPortsCount;
    [ObservableProperty] private int _streamsFoundCount;
    [ObservableProperty] private EndpointViewModel? _selectedEndpoint;

    public ObservableCollection<EndpointViewModel> Endpoints { get; } = [];
    public ScanSettingsViewModel Settings { get; }
    public PreviewViewModel Preview { get; }

    public MainViewModel(ScanOrchestrator orchestrator, ResultsManager resultsManager,
        ScanSettingsViewModel settings, PreviewViewModel preview)
    {
        _orchestrator = orchestrator;
        _resultsManager = resultsManager;
        Settings = settings;
        Preview = preview;

        _orchestrator.EndpointFound += OnEndpointFound;
    }

    partial void OnSelectedEndpointChanged(EndpointViewModel? value)
    {
        if (value != null)
            Preview.PlayStreamCommand.Execute(value.FullUrl);
    }

    private void OnEndpointFound(RtspEndpoint endpoint)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Endpoints.Add(new EndpointViewModel(endpoint));
        });
    }

    [RelayCommand]
    private async Task StartScanAsync()
    {
        if (IsScanning) return;

        IsScanning = true;
        Endpoints.Clear();
        _scanCts = new CancellationTokenSource();
        StatusText = "Сканирование...";
        StreamsFoundCount = 0;

        var options = Settings.ToScanOptions();
        var progress = new Progress<ScanProgress>(p =>
        {
            ProgressPercent = p.PercentComplete;
            ScannedCount = p.ScannedTargets;
            TotalCount = p.TotalTargets;
            OpenPortsCount = p.OpenPorts;
            StreamsFoundCount = p.ValidStreams;
            StatusText = p.CurrentPhase;
        });

        try
        {
            _lastResult = await _orchestrator.RunScanAsync(options, progress, _scanCts.Token);
            StatusText = $"Завершено. Найдено потоков: {_lastResult.Endpoints.Count}";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Сканирование отменено";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
            _scanCts.Dispose();
            _scanCts = null;
        }
    }

    [RelayCommand]
    private void StopScan()
    {
        _scanCts?.Cancel();
        StatusText = "Отмена...";
    }

    [RelayCommand]
    private async Task SaveResultsAsync()
    {
        if (_lastResult == null && Endpoints.Count == 0) return;

        var dialog = new SaveFileDialog
        {
            Filter = "JSON файлы (*.json)|*.json",
            DefaultExt = ".json",
            FileName = $"rtsp_scan_{DateTime.Now:yyyyMMdd_HHmmss}"
        };

        if (dialog.ShowDialog() != true) return;

        var result = _lastResult ?? new ScanResult
        {
            ScanStarted = DateTime.Now,
            ScanFinished = DateTime.Now,
            Endpoints = Endpoints.Select(e => e.Model).ToList()
        };

        await _resultsManager.SaveAsync(result, dialog.FileName);
        StatusText = "Результаты сохранены";
    }

    [RelayCommand]
    private async Task LoadResultsAsync()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "JSON файлы (*.json)|*.json",
            DefaultExt = ".json"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            _lastResult = await _resultsManager.LoadAsync(dialog.FileName);
            Endpoints.Clear();
            foreach (var ep in _lastResult.Endpoints)
                Endpoints.Add(new EndpointViewModel(ep));
            StatusText = $"Загружено {_lastResult.Endpoints.Count} результатов";
            StreamsFoundCount = _lastResult.Endpoints.Count;
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка загрузки: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ExportUrlsAsync()
    {
        if (Endpoints.Count == 0) return;

        var dialog = new SaveFileDialog
        {
            Filter = "Текстовый файл (*.txt)|*.txt|CSV файл (*.csv)|*.csv",
            DefaultExt = ".txt",
            FileName = $"rtsp_urls_{DateTime.Now:yyyyMMdd_HHmmss}"
        };

        if (dialog.ShowDialog() != true) return;

        await _resultsManager.ExportUrlsAsync(Endpoints.Select(e => e.Model), dialog.FileName);
        StatusText = "URL экспортированы";
    }

    [RelayCommand]
    private void CopyUrl()
    {
        if (SelectedEndpoint == null) return;
        Clipboard.SetText(SelectedEndpoint.FullUrl);
        StatusText = "URL скопирован в буфер";
    }
}
