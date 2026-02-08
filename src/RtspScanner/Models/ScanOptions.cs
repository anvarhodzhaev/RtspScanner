namespace RtspScanner.Models;

public class ScanOptions
{
    public string IpRangeExpression { get; set; } = "192.168.1.0/24";
    public int[] Ports { get; set; } = [554, 8554, 8080, 1935, 5554, 80];
    public int MaxConcurrentScans { get; set; } = 128;
    public int TcpConnectTimeoutMs { get; set; } = 1500;
    public int RtspTimeoutMs { get; set; } = 3000;
    public bool ProbeAllPaths { get; set; } = true;
    public string? Username { get; set; }
    public string? Password { get; set; }
}
