using System.Diagnostics;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using HardesSystemMonitor.Models;

namespace HardesSystemMonitor.Services;

public sealed class DriverEventScannerService
{
    private static readonly string[] Keywords =
    [
        "display",
        "driver",
        "nvlddmkm",
        "nvidia",
        "amdkmdag",
        "amdwddmg",
        "amd",
        "igfx",
        "intel graphics",
        "kernel-pnp",
        "driverframeworks",
        "whea-logger",
        "storahci",
        "stornvme",
        "disk"
    ];

    public IReadOnlyList<DriverIssue> ScanRecentIssues(int days = 7, int maxResults = 14)
    {
        var result = new List<DriverIssue>();

        if (!OperatingSystem.IsWindows())
        {
            result.Add(CreateInfo("Scanner", "Сканер журналов доступен только на Windows."));
            return result;
        }

        var since = DateTime.Now.AddDays(-Math.Abs(days));

        try
        {
            ScanLog("System", since, maxResults, result);
            ScanLog("Application", since, Math.Max(4, maxResults / 2), result);
        }
        catch (Exception ex)
        {
            result.Add(new DriverIssue
            {
                Time = DateTime.Now,
                Source = "Scanner",
                Level = "ERROR",
                EventId = "—",
                Message = "Не удалось прочитать журнал Windows: " + Trim(ex.Message, 220),
                LevelBrush = Brushes.OrangeRed
            });
        }

        var filtered = result
            .OrderByDescending(i => i.Time)
            .Take(maxResults)
            .ToList();

        if (filtered.Count == 0)
            filtered.Add(CreateInfo("Windows Event Log", $"За последние {days} дн. явных ошибок драйверов не найдено."));

        return filtered;
    }

    private static void ScanLog(string logName, DateTime since, int maxResults, List<DriverIssue> result)
    {
        using var log = new EventLog(logName);

        for (var i = log.Entries.Count - 1; i >= 0 && result.Count < maxResults * 2; i--)
        {
            EventLogEntry entry;

            try
            {
                entry = log.Entries[i];
            }
            catch
            {
                continue;
            }

            if (entry.TimeGenerated < since)
                break;

            if (entry.EntryType != EventLogEntryType.Error && entry.EntryType != EventLogEntryType.Warning)
                continue;

            var source = entry.Source ?? "";
            var message = SafeMessage(entry);
            var haystack = (source + " " + message).ToLowerInvariant();

            if (!Keywords.Any(k => haystack.Contains(k, StringComparison.OrdinalIgnoreCase)))
                continue;

            result.Add(new DriverIssue
            {
                Time = entry.TimeGenerated,
                Source = string.IsNullOrWhiteSpace(source) ? logName : source,
                Level = entry.EntryType == EventLogEntryType.Error ? "ERROR" : "WARNING",
                EventId = entry.InstanceId.ToString(),
                Message = Trim(message, 260),
                LevelBrush = BrushForLevel(entry.EntryType)
            });
        }
    }

    private static string SafeMessage(EventLogEntry entry)
    {
        try
        {
            return string.IsNullOrWhiteSpace(entry.Message)
                ? "Событие без текстового описания."
                : Normalize(entry.Message);
        }
        catch
        {
            return "Не удалось прочитать текст события.";
        }
    }

    private static DriverIssue CreateInfo(string source, string message)
    {
        return new DriverIssue
        {
            Time = DateTime.Now,
            Source = source,
            Level = "OK",
            EventId = "—",
            Message = message,
            LevelBrush = Brushes.LightGreen
        };
    }

    private static Brush BrushForLevel(EventLogEntryType type)
    {
        return type switch
        {
            EventLogEntryType.Error => Brushes.OrangeRed,
            EventLogEntryType.Warning => Brushes.Orange,
            _ => Brushes.LightGray
        };
    }

    private static string Normalize(string text)
    {
        return text
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Replace("\t", " ")
            .Trim();
    }

    private static string Trim(string text, int maxLength)
    {
        text = Normalize(text);
        return text.Length <= maxLength ? text : text[..maxLength] + "…";
    }
}
