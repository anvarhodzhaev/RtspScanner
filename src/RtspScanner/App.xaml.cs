using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using RtspScanner.Services;
using RtspScanner.ViewModels;
using RtspScanner.Views;

namespace RtspScanner;

public partial class App : Application
{
    private IServiceProvider _services = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var sc = new ServiceCollection();

        // Services
        sc.AddSingleton<NetworkScanner>();
        sc.AddSingleton<RtspProber>();
        sc.AddSingleton<ScanOrchestrator>();
        sc.AddSingleton<ResultsManager>();

        // ViewModels
        sc.AddSingleton<ScanSettingsViewModel>();
        sc.AddSingleton<PreviewViewModel>();
        sc.AddSingleton<MainViewModel>();

        // Views
        sc.AddTransient<MainWindow>();

        _services = sc.BuildServiceProvider();

        var mainWindow = _services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_services is IDisposable disposable)
            disposable.Dispose();
        base.OnExit(e);
    }
}
