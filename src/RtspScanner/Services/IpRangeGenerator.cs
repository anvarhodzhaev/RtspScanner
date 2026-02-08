using System.Net;

namespace RtspScanner.Services;

public static class IpRangeGenerator
{
    public static IEnumerable<IPAddress> Generate(string expression)
    {
        expression = expression.Trim();

        // CIDR: 192.168.1.0/24
        if (expression.Contains('/'))
            return GenerateFromCidr(expression);

        // Range: 192.168.1.1-254
        if (expression.Contains('-'))
            return GenerateFromRange(expression);

        // Comma-separated: 192.168.1.1,192.168.1.2
        if (expression.Contains(','))
            return expression.Split(',').Select(s => IPAddress.Parse(s.Trim()));

        // Single IP
        return [IPAddress.Parse(expression)];
    }

    private static IEnumerable<IPAddress> GenerateFromCidr(string cidr)
    {
        var parts = cidr.Split('/');
        var ip = IPAddress.Parse(parts[0]);
        int prefixLength = int.Parse(parts[1]);

        var ipBytes = ip.GetAddressBytes();
        uint ipInt = (uint)(ipBytes[0] << 24 | ipBytes[1] << 16 | ipBytes[2] << 8 | ipBytes[3]);

        uint mask = prefixLength == 0 ? 0 : 0xFFFFFFFF << (32 - prefixLength);
        uint network = ipInt & mask;
        uint broadcast = network | ~mask;

        // Skip network and broadcast addresses for /24 and smaller
        uint start = prefixLength >= 24 ? network + 1 : network;
        uint end = prefixLength >= 24 ? broadcast - 1 : broadcast;

        for (uint i = start; i <= end; i++)
        {
            yield return new IPAddress(new byte[]
            {
                (byte)(i >> 24),
                (byte)(i >> 16),
                (byte)(i >> 8),
                (byte)i
            });
        }
    }

    private static IEnumerable<IPAddress> GenerateFromRange(string range)
    {
        // Format: 192.168.1.1-254
        int dashIndex = range.LastIndexOf('-');
        string startIpStr = range[..dashIndex];
        string endPart = range[(dashIndex + 1)..];

        var startIp = IPAddress.Parse(startIpStr);
        var startBytes = startIp.GetAddressBytes();

        if (byte.TryParse(endPart, out byte endByte))
        {
            // Short form: 192.168.1.1-254
            for (int i = startBytes[3]; i <= endByte; i++)
            {
                yield return new IPAddress(new byte[] { startBytes[0], startBytes[1], startBytes[2], (byte)i });
            }
        }
        else
        {
            // Full form: 192.168.1.1-192.168.1.254
            var endIp = IPAddress.Parse(endPart);
            var endBytes = endIp.GetAddressBytes();

            uint start = (uint)(startBytes[0] << 24 | startBytes[1] << 16 | startBytes[2] << 8 | startBytes[3]);
            uint end = (uint)(endBytes[0] << 24 | endBytes[1] << 16 | endBytes[2] << 8 | endBytes[3]);

            for (uint i = start; i <= end; i++)
            {
                yield return new IPAddress(new byte[]
                {
                    (byte)(i >> 24),
                    (byte)(i >> 16),
                    (byte)(i >> 8),
                    (byte)i
                });
            }
        }
    }
}
