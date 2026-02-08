namespace RtspScanner.Models;

public class ScanResult
{
    public DateTime ScanStarted { get; set; }
    public DateTime ScanFinished { get; set; }
    public string IpRange { get; set; } = "";
    public int TotalTargetsScanned { get; set; }
    public List<RtspEndpoint> Endpoints { get; set; } = [];
}
