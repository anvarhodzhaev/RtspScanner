using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;

namespace RtspScanner.ViewModels;

public partial class PreviewViewModel : ObservableObject, IDisposable
{
    private LibVLC? _libVlc;
    private MediaPlayer? _mediaPlayer;

    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private string _currentUrl = "";
    [ObservableProperty] private string _statusText = "Нет потока";

    public MediaPlayer? MediaPlayer => _mediaPlayer;

    public void Initialize()
    {
        LibVLCSharp.Shared.Core.Initialize();
        _libVlc = new LibVLC("--no-audio");
        _mediaPlayer = new MediaPlayer(_libVlc);
        _mediaPlayer.EndReached += (_, _) =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                IsPlaying = false;
                StatusText = "Воспроизведение завершено";
            });
        };
        _mediaPlayer.EncounteredError += (_, _) =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                IsPlaying = false;
                StatusText = "Ошибка воспроизведения";
            });
        };
    }

    [RelayCommand]
    private void PlayStream(string? rtspUrl)
    {
        if (string.IsNullOrWhiteSpace(rtspUrl) || _libVlc == null || _mediaPlayer == null) return;

        StopStream();

        using var media = new Media(_libVlc, rtspUrl, FromType.FromLocation);
        media.AddOption(":network-caching=300");
        media.AddOption(":rtsp-tcp");
        _mediaPlayer.Play(media);
        CurrentUrl = rtspUrl;
        IsPlaying = true;
        StatusText = "Воспроизведение...";
    }

    [RelayCommand]
    private void StopStream()
    {
        if (_mediaPlayer?.IsPlaying == true)
            _mediaPlayer.Stop();
        IsPlaying = false;
        StatusText = "Остановлено";
    }

    public void Dispose()
    {
        _mediaPlayer?.Dispose();
        _libVlc?.Dispose();
    }
}
