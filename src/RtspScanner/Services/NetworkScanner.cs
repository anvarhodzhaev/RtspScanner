using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using RtspScanner.Models;

namespace RtspScanner.Services;

public class NetworkScanner
{
    public async IAsyncEnumerable<ScanTarget> ScanPortsAsync(
        IEnumerable<IPAddress> addresses,
        int[] ports,
        int timeoutMs,
        int maxConcurrency,
        IProgress<ScanProgress> progress,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var channel = Channel.CreateUnbounded<ScanTarget>();
        var progressData = new ScanProgress { CurrentPhase = "Сканирование портов" };

        var addressList = addresses.ToList();
        progressData.TotalTargets = addressList.Count * ports.Length;
        progress.Report(Clone(progressData));

        var scanTask = Task.Run(async () =>
        {
            using var semaphore = new SemaphoreSlim(maxConcurrency);
            var tasks = new List<Task>();

            foreach (var ip in addressList)
            {
                foreach (var port in ports)
                {
                    if (ct.IsCancellationRequested) break;

                    await semaphore.WaitAsync(ct);
                    tasks.Add(Task.Run(async () =>
                    {
                        try
                        {
                            using var tcp = new TcpClient();
                            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                            cts.CancelAfter(timeoutMs);
                            await tcp.ConnectAsync(ip, port, cts.Token);

                            var target = new ScanTarget(ip, port);
                            await channel.Writer.WriteAsync(target, ct);

                            Interlocked.Increment(ref progressData.OpenPorts);
                        }
                        catch
                        {
                            // Connection refused or timed out
                        }
                        finally
                        {
                            Interlocked.Increment(ref progressData.ScannedTargets);
                            semaphore.Release();

                            if (progressData.ScannedTargets % 50 == 0 || progressData.ScannedTargets == progressData.TotalTargets)
                                progress.Report(Clone(progressData));
                        }
                    }, ct));
                }
            }

            try { await Task.WhenAll(tasks); } catch { /* cancelled */ }
            channel.Writer.Complete();
        }, ct);

        await foreach (var target in channel.Reader.ReadAllAsync(ct))
        {
            yield return target;
        }

        await scanTask;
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
