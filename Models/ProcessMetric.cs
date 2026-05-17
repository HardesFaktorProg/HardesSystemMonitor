using HardesSystemMonitor.Utils;

namespace HardesSystemMonitor.Models;

public sealed class ProcessMetric : ObservableObject
{
    public string Name { get; init; } = "";
    public int Pid { get; init; }
    public double CpuPercent { get; init; }
    public long MemoryBytes { get; init; }

    public string CpuText => $"{CpuPercent:0.0}%";
    public string MemoryText => FormatBytes(MemoryBytes);

    private static string FormatBytes(double bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var i = 0;
        while (bytes >= 1024 && i < units.Length - 1)
        {
            bytes /= 1024;
            i++;
        }

        return $"{bytes:0.##} {units[i]}";
    }
}
