using CommunityToolkit.Mvvm.ComponentModel;
using RtspScanner.Models;

namespace RtspScanner.ViewModels;

public partial class ScanSettingsViewModel : ObservableObject
{
    [ObservableProperty] private string _ipRange = "192.168.1.0/24";
    [ObservableProperty] private string _ports = "554, 8554, 8080, 1935, 5554, 80";
    [ObservableProperty] private int _maxConcurrency = 128;
    [ObservableProperty] private int _tcpTimeout = 1500;
    [ObservableProperty] private int _rtspTimeout = 3000;
    [ObservableProperty] private bool _probeAllPaths = true;
    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";

    public ScanOptions ToScanOptions()
    {
        var portArray = Ports
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => int.TryParse(p, out int v) ? v : -1)
            .Where(p => p > 0 && p <= 65535)
            .ToArray();

        return new ScanOptions
        {
            IpRangeExpression = IpRange.Trim(),
            Ports = portArray.Length > 0 ? portArray : [554],
            MaxConcurrentScans = MaxConcurrency,
            TcpConnectTimeoutMs = TcpTimeout,
            RtspTimeoutMs = RtspTimeout,
            ProbeAllPaths = ProbeAllPaths,
            Username = string.IsNullOrWhiteSpace(Username) ? null : Username,
            Password = string.IsNullOrWhiteSpace(Password) ? null : Password
        };
    }
}
