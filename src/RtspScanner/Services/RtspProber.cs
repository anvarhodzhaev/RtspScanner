using System.Net.Sockets;
using System.Text;
using RtspScanner.Helpers;
using RtspScanner.Models;

namespace RtspScanner.Services;

public class RtspProber
{
    public async Task<List<RtspEndpoint>> ProbeAsync(ScanTarget target, ScanOptions options, CancellationToken ct)
    {
        var endpoints = new List<RtspEndpoint>();
        string ip = target.Address.ToString();
        int port = target.Port;

        // First check if it's an RTSP server via OPTIONS
        bool isRtsp = await CheckRtspOptionsAsync(ip, port, options.RtspTimeoutMs, ct);
        if (!isRtsp) return endpoints;

        var paths = options.ProbeAllPaths ? RtspPathDatabase.CommonPaths : ["/"];

        foreach (string path in paths)
        {
            if (ct.IsCancellationRequested) break;

            try
            {
                var endpoint = await SendDescribeAsync(ip, port, path, options, ct);
                if (endpoint != null)
                    endpoints.Add(endpoint);
            }
            catch
            {
                // Skip failed paths
            }
        }

        return endpoints;
    }

    private async Task<bool> CheckRtspOptionsAsync(string ip, int port, int timeoutMs, CancellationToken ct)
    {
        try
        {
            using var tcp = new TcpClient();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeoutMs);
            await tcp.ConnectAsync(ip, port, cts.Token);

            var stream = tcp.GetStream();
            string request = $"OPTIONS rtsp://{ip}:{port}/ RTSP/1.0\r\nCSeq: 1\r\nUser-Agent: RtspScanner/1.0\r\n\r\n";
            byte[] requestBytes = Encoding.ASCII.GetBytes(request);
            await stream.WriteAsync(requestBytes, cts.Token);

            var buffer = new byte[4096];
            int bytesRead = await stream.ReadAsync(buffer, cts.Token);
            string response = Encoding.ASCII.GetString(buffer, 0, bytesRead);

            return response.StartsWith("RTSP/1.0");
        }
        catch
        {
            return false;
        }
    }

    private async Task<RtspEndpoint?> SendDescribeAsync(string ip, int port, string path, ScanOptions options, CancellationToken ct)
    {
        using var tcp = new TcpClient();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(options.RtspTimeoutMs);
        await tcp.ConnectAsync(ip, port, cts.Token);

        var stream = tcp.GetStream();
        string url = $"rtsp://{ip}:{port}{path}";

        string authHeader = "";
        if (!string.IsNullOrEmpty(options.Username))
        {
            string credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{options.Username}:{options.Password ?? ""}"));
            authHeader = $"Authorization: Basic {credentials}\r\n";
        }

        string request = $"DESCRIBE {url} RTSP/1.0\r\nCSeq: 2\r\nAccept: application/sdp\r\n{authHeader}User-Agent: RtspScanner/1.0\r\n\r\n";
        byte[] requestBytes = Encoding.ASCII.GetBytes(request);
        await stream.WriteAsync(requestBytes, cts.Token);

        var buffer = new byte[8192];
        int totalRead = 0;
        // Read response, possibly in multiple chunks
        do
        {
            int bytesRead = await stream.ReadAsync(buffer.AsMemory(totalRead, buffer.Length - totalRead), cts.Token);
            if (bytesRead == 0) break;
            totalRead += bytesRead;
            // If we've read the full headers and content, stop
            string partial = Encoding.ASCII.GetString(buffer, 0, totalRead);
            if (partial.Contains("\r\n\r\n") && totalRead > 200) break;
        } while (totalRead < buffer.Length);

        string response = Encoding.ASCII.GetString(buffer, 0, totalRead);

        if (response.Contains("RTSP/1.0 401"))
        {
            return new RtspEndpoint
            {
                IpAddress = ip,
                Port = port,
                Path = path,
                Status = EndpointStatus.AuthRequired,
                RequiresAuth = true,
                DiscoveredAt = DateTime.Now
            };
        }

        if (!response.Contains("RTSP/1.0 200")) return null;

        var endpoint = new RtspEndpoint
        {
            IpAddress = ip,
            Port = port,
            Path = path,
            Status = EndpointStatus.StreamValidated,
            DiscoveredAt = DateTime.Now
        };

        // Parse SDP content
        int sdpStart = response.IndexOf("\r\n\r\n");
        if (sdpStart >= 0)
        {
            string sdp = response[(sdpStart + 4)..];
            endpoint.SdpContent = sdp;
            ParseSdp(sdp, endpoint);
        }

        return endpoint;
    }

    private static void ParseSdp(string sdp, RtspEndpoint endpoint)
    {
        foreach (var line in sdp.Split('\n'))
        {
            string trimmed = line.Trim();

            if (trimmed.StartsWith("a=rtpmap:") && endpoint.VideoCodec == null)
            {
                // a=rtpmap:96 H264/90000
                string payload = trimmed.Split(' ', 2).ElementAtOrDefault(1) ?? "";
                if (payload.Contains("H264", StringComparison.OrdinalIgnoreCase))
                    endpoint.VideoCodec = "H.264";
                else if (payload.Contains("H265", StringComparison.OrdinalIgnoreCase) ||
                         payload.Contains("HEVC", StringComparison.OrdinalIgnoreCase))
                    endpoint.VideoCodec = "H.265";
                else if (payload.Contains("MPEG4", StringComparison.OrdinalIgnoreCase))
                    endpoint.VideoCodec = "MPEG-4";
                else if (payload.Contains("JPEG", StringComparison.OrdinalIgnoreCase))
                    endpoint.VideoCodec = "MJPEG";
                else if (payload.Contains("PCMU", StringComparison.OrdinalIgnoreCase) ||
                         payload.Contains("PCMA", StringComparison.OrdinalIgnoreCase) ||
                         payload.Contains("AAC", StringComparison.OrdinalIgnoreCase))
                    endpoint.AudioCodec = payload.Split('/')[0];
            }

            if (trimmed.StartsWith("a=x-dimensions:") || trimmed.StartsWith("a=framesize:"))
            {
                // a=x-dimensions:1920,1080 or a=framesize:96 1920-1080
                string dims = trimmed.Split(':').Last().Trim();
                dims = dims.Replace(',', 'x').Replace('-', 'x').Replace(' ', 'x');
                // Remove payload type if present (e.g., "96 1920x1080" → "1920x1080")
                if (dims.Contains('x'))
                {
                    var parts = dims.Split('x');
                    if (parts.Length >= 2)
                    {
                        string w = parts[^2];
                        string h = parts[^1];
                        endpoint.Resolution = $"{w}x{h}";
                    }
                }
            }
        }
    }
}
