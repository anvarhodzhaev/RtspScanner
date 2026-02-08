namespace RtspScanner.Models;

public class ScanProgress
{
    public int TotalTargets;
    public int ScannedTargets;
    public int OpenPorts;
    public int ValidStreams;
    public int FailedProbes;
    public string CurrentPhase = "";
    public double PercentComplete => TotalTargets == 0 ? 0 : (double)ScannedTargets / TotalTargets * 100;
}
