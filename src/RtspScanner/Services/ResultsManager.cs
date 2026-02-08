using System.IO;
using System.Text;
using System.Text.Json;
using RtspScanner.Models;

namespace RtspScanner.Services;

public class ResultsManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task SaveAsync(ScanResult result, string filePath)
    {
        var json = JsonSerializer.Serialize(result, JsonOptions);
        await File.WriteAllTextAsync(filePath, json, Encoding.UTF8);
    }

    public async Task<ScanResult> LoadAsync(string filePath)
    {
        var json = await File.ReadAllTextAsync(filePath, Encoding.UTF8);
        return JsonSerializer.Deserialize<ScanResult>(json, JsonOptions)
            ?? throw new InvalidDataException("Failed to deserialize scan result");
    }

    public async Task ExportUrlsAsync(IEnumerable<RtspEndpoint> endpoints, string filePath)
    {
        string ext = Path.GetExtension(filePath).ToLowerInvariant();

        if (ext == ".csv")
        {
            var sb = new StringBuilder();
            sb.AppendLine("IP,Port,Path,URL,Status,VideoCodec,Resolution");
            foreach (var ep in endpoints)
            {
                sb.AppendLine($"{ep.IpAddress},{ep.Port},{Escape(ep.Path)},{Escape(ep.FullUrl)},{ep.Status},{ep.VideoCodec ?? ""},{ep.Resolution ?? ""}");
            }
            await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
        }
        else
        {
            var lines = endpoints.Select(ep => ep.FullUrl);
            await File.WriteAllLinesAsync(filePath, lines, Encoding.UTF8);
        }
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
