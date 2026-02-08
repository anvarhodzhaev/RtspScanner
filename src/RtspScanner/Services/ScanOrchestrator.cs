using RtspScanner.Models;

namespace RtspScanner.Services;

public class ScanOrchestrator
{
    private readonly NetworkScanner _networkScanner;
    private readonly RtspProber _rtspProber;

    public ScanOrchestrator(NetworkScanner networkScanner, RtspProber rtspProber)
    {
        _networkScanner = networkScanner;
        _rtspProber = rtspProber;
    }

    public event Action<RtspEndpoint>? EndpointFound;

    public async Task<ScanResult> RunScanAsync(ScanOptions options, IProgress<ScanProgress> progress, CancellationToken ct)
    {
        var result = new ScanResult
        {
            ScanStarted = DateTime.Now,
            IpRange = options.IpRangeExpression
        };

        var addresses = IpRangeGenerator.Generate(options.IpRangeExpression).ToList();
        result.TotalTargetsScanned = addresses.Count * options.Ports.Length;

        using var probeSemaphore = new SemaphoreSlim(32);
        var probeTasks = new List<Task>();

        var progressData = new ScanProgress
        {
            TotalTargets = result.TotalTargetsScanned,
            CurrentPhase = "Сканирование портов"
        };

        var portScanProgress = new Progress<ScanProgress>(p =>
        {
            progressData.ScannedTargets = p.ScannedTargets;
            progressData.TotalTargets = p.TotalTargets;
            progressData.OpenPorts = p.OpenPorts;
            progress.Report(Clone(progressData));
        });

        await foreach (var target in _networkScanner.ScanPortsAsync(
            addresses, options.Ports, options.TcpConnectTimeoutMs,
            options.MaxConcurrentScans, portScanProgress, ct))
        {
            await probeSemaphore.WaitAsync(ct);
            probeTasks.Add(Task.Run(async () =>
            {
                try
                {
                    progressData.CurrentPhase = $"RTSP проверка {target.Address}:{target.Port}";

                    var endpoints = await _rtspProber.ProbeAsync(target, options, ct);
                    foreach (var ep in endpoints)
                    {
                        lock (result.Endpoints) { result.Endpoints.Add(ep); }
                        Interlocked.Increment(ref progressData.ValidStreams);
                        EndpointFound?.Invoke(ep);
                    }

                    if (endpoints.Count == 0)
                        Interlocked.Increment(ref progressData.FailedProbes);

                    progress.Report(Clone(progressData));
                }
                catch
                {
                    Interlocked.Increment(ref progressData.FailedProbes);
                }
                finally
                {
                    probeSemaphore.Release();
                }
            }, ct));
        }

        try { await Task.WhenAll(probeTasks); } catch { /* cancelled */ }

        result.ScanFinished = DateTime.Now;
        return result;
    }

    private static ScanProgress Clone(ScanProgress p) => new()
    {
        TotalTargets = p.TotalTargets,
        ScannedTargets = p.ScannedTargets,
        OpenPorts = p.OpenPorts,
        ValidStreams = p.ValidStreams,
        FailedProbes = p.FailedProbes,
        CurrentPhase = p.CurrentPhase
    };
}
