using System.Net;

namespace RtspScanner.Models;

public record ScanTarget(IPAddress Address, int Port);
