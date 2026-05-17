using System.Globalization;
using System.IO;
using System.Text;
using HardesSystemMonitor.Models;

namespace HardesSystemMonitor.Services;

public sealed class CsvExportService
{
    private const char Separator = ';';

    public void ExportCurrentReport(
        string path,
        string systemStatus,
        string healthScoreText,
        HardwareSnapshot? hardware,
        MemorySnapshot? memory,
        IEnumerable<MetricCard> cards,
        IEnumerable<SensorMetric> sensors,
        IEnumerable<DiskMetric> disks,
        IEnumerable<NetworkMetric> networks,
        IEnumerable<ProcessMetric> processes,
        IEnumerable<DriverIssue> driverIssues)
    {
        var lines = new List<string>
        {
            Join("section", "name", "value", "status", "details", "time")
        };

        var time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        Add(lines, "System", "Status", systemStatus, healthScoreText, "Current PC health state", time);

        foreach (var card in cards)
            Add(lines, "Overview", card.Title, card.Primary, "", card.Secondary, time);

        if (hardware != null)
        {
            Add(lines, "Hardware", "CPU Temperature", Format(hardware.CpuTemperature, "°C"), TemperatureStatus(hardware.CpuTemperature, 75, 85), "CPU package/average temperature", hardware.Time.ToString("yyyy-MM-dd HH:mm:ss"));
            Add(lines, "Hardware", "GPU Temperature", Format(hardware.GpuTemperature, "°C"), TemperatureStatus(hardware.GpuTemperature, 75, 83), "GPU core temperature", hardware.Time.ToString("yyyy-MM-dd HH:mm:ss"));
            Add(lines, "Hardware", "GPU Hot Spot", Format(hardware.GpuHotSpotTemperature, "°C"), TemperatureStatus(hardware.GpuHotSpotTemperature, 85, 95), "GPU hotspot/junction if supported", hardware.Time.ToString("yyyy-MM-dd HH:mm:ss"));
            Add(lines, "Hardware", "CPU Power", Format(hardware.CpuPower, "W"), "", "CPU package power", hardware.Time.ToString("yyyy-MM-dd HH:mm:ss"));
            Add(lines, "Hardware", "GPU Power", Format(hardware.GpuPower, "W"), "", "GPU board/chip power", hardware.Time.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        if (memory != null)
            Add(lines, "Memory", "RAM Usage", memory.UsedPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%", memory.UsedPercent >= 90 ? "WARNING" : "OK", $"Used {FormatBytes(memory.UsedBytes)} / {FormatBytes(memory.TotalBytes)}", time);

        foreach (var sensor in sensors)
            Add(lines, "Sensor", $"{sensor.Category} / {sensor.Name}", sensor.Value, sensor.Status, "", time);

        foreach (var disk in disks)
            Add(lines, "Disk", disk.Name, disk.UsageText, disk.StatusBrush.ToString() ?? "", $"{disk.Format}; {disk.TemperatureText}", time);

        foreach (var network in networks)
            Add(lines, "Network", network.Name, network.SpeedText, "", network.TotalText, time);

        foreach (var process in processes)
            Add(lines, "Process", process.Name, process.CpuText, $"PID {process.Pid}", "RAM " + process.MemoryText, time);

        foreach (var issue in driverIssues)
            Add(lines, "DriverEvent", issue.Source, issue.Level, "EventId " + issue.EventId, issue.Message, issue.Time.ToString("yyyy-MM-dd HH:mm:ss"));

        File.WriteAllLines(path, lines, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    public void CopyHistory(string sourcePath, string destinationPath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Файл истории ещё не создан.", sourcePath);

        File.Copy(sourcePath, destinationPath, overwrite: true);
    }

    private static void Add(List<string> lines, string section, string name, string value, string status, string details, string time)
    {
        lines.Add(Join(section, name, value, status, details, time));
    }

    private static string Join(params string?[] values)
    {
        return string.Join(Separator, values.Select(Escape));
    }

    private static string Escape(string? value)
    {
        value ??= "";
        var mustQuote = value.Contains(Separator) || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
        value = value.Replace("\r", " ").Replace("\n", " ").Replace("\"", "\"\"");
        return mustQuote ? "\"" + value + "\"" : value;
    }

    private static string Format(float? value, string suffix)
    {
        return value.HasValue ? value.Value.ToString("0.###", CultureInfo.InvariantCulture) + suffix : "";
    }

    private static string TemperatureStatus(float? value, double warn, double critical)
    {
        if (!value.HasValue) return "UNKNOWN";
        if (value >= critical) return "CRITICAL";
        if (value >= warn) return "WARNING";
        return "OK";
    }

    private static string FormatBytes(double bytes)
    {
        if (bytes <= 0)
            return "—";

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
