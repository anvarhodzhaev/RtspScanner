namespace RtspScanner.Models;

public enum EndpointStatus
{
    PortOpen,
    RtspResponding,
    StreamValidated,
    AuthRequired,
    Failed
}

public class RtspEndpoint
{
    public string IpAddress { get; set; } = "";
    public int Port { get; set; }
    public string Path { get; set; } = "";
    public string FullUrl => $"rtsp://{IpAddress}:{Port}{Path}";
    public bool RequiresAuth { get; set; }
    public string? SdpContent { get; set; }
    public string? VideoCodec { get; set; }
    public string? AudioCodec { get; set; }
    public string? Resolution { get; set; }
    public DateTime DiscoveredAt { get; set; } = DateTime.Now;
    public EndpointStatus Status { get; set; }
}
