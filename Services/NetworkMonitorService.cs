using System.Net.NetworkInformation;
using HardesSystemMonitor.Models;

namespace HardesSystemMonitor.Services;

public sealed class NetworkMonitorService
{
    private readonly Dictionary<string, NetworkSample> _previous = new();

    public IReadOnlyList<NetworkMetric> GetSnapshot()
    {
        var now = DateTime.UtcNow;
        var result = new List<NetworkMetric>();

        var interfaces = NetworkInterface.GetAllNetworkInterfaces()
            .Where(i => i.OperationalStatus == OperationalStatus.Up &&
                        i.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        i.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            .ToList();

        foreach (var ni in interfaces)
        {
            try
            {
                var stats = ni.GetIPv4Statistics();
                var received = stats.BytesReceived;
                var sent = stats.BytesSent;

                var key = ni.Id;
                var downPerSec = 0d;
                var upPerSec = 0d;

                if (_previous.TryGetValue(key, out var old))
                {
                    var seconds = Math.Max((now - old.Time).TotalSeconds, 0.001);
                    downPerSec = Math.Max(0, (received - old.ReceivedBytes) / seconds);
                    upPerSec = Math.Max(0, (sent - old.SentBytes) / seconds);
                }

                _previous[key] = new NetworkSample(now, received, sent);

                result.Add(new NetworkMetric
                {
                    Name = ni.Name,
                    SpeedText = $"↓ {FormatBytes(downPerSec)}/s   ↑ {FormatBytes(upPerSec)}/s",
                    TotalText = $"Всего: ↓ {FormatBytes(received)}   ↑ {FormatBytes(sent)}"
                });
            }
            catch
            {
                // Some adapters can deny counters. Ignore.
            }
        }

        if (result.Count == 0)
        {
            result.Add(new NetworkMetric
            {
                Name = "Сетевой адаптер не найден",
                SpeedText = "—",
                TotalText = "Нет активного адаптера"
            });
        }

        return result;
    }

    private readonly record struct NetworkSample(DateTime Time, long ReceivedBytes, long SentBytes);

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
