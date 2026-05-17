using System.IO;
using Media = System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using HardesSystemMonitor.Models;

namespace HardesSystemMonitor.Services;

public sealed class DiskService
{
    public IReadOnlyList<DiskMetric> GetDisks(IReadOnlyList<StorageTemperature> temperatures)
    {
        var result = new List<DiskMetric>();

        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
        {
            try
            {
                if (!drive.IsReady)
                    continue;

                var total = drive.TotalSize;
                var free = drive.AvailableFreeSpace;
                var used = total - free;
                var usedPercent = total <= 0 ? 0 : used * 100.0 / total;
                var freePercent = 100 - usedPercent;

                var temp = temperatures
                    .FirstOrDefault(t => drive.Name.StartsWith(t.Name, StringComparison.OrdinalIgnoreCase) ||
                                         t.Name.Contains(drive.VolumeLabel, StringComparison.OrdinalIgnoreCase))
                    ?.Temperature;

                var brush = Brushes.LightGray;

                if (freePercent < 10 || temp >= 60)
                    brush = Brushes.OrangeRed;
                else if (freePercent < 20 || temp >= 50)
                    brush = Brushes.Orange;
                else
                    brush = Brushes.LightGreen;

                result.Add(new DiskMetric
                {
                    Name = $"{drive.Name} {drive.VolumeLabel}".Trim(),
                    Format = $"{drive.DriveFormat} • свободно {FormatBytes(free)} из {FormatBytes(total)}",
                    UsageText = $"Занято {usedPercent:0.0}%",
                    UsedPercent = usedPercent,
                    TemperatureText = temp.HasValue ? $"Температура: {temp:0}°C" : "Температура: —",
                    StatusBrush = brush
                });
            }
            catch
            {
                // Some removable/virtual drives can throw. Ignore them.
            }
        }

        return result;
    }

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
