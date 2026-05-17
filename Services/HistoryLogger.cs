using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using HardesSystemMonitor.Models;

namespace HardesSystemMonitor.Services;

public sealed class HistoryLogger
{
    public string LogFolder { get; }
    public string CsvPath => Path.Combine(LogFolder, "hardware_history_v11.csv");
    private string AlertsPath => Path.Combine(LogFolder, "alerts.log");

    public HistoryLogger()
    {
        LogFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HardesSystemMonitor");

        Directory.CreateDirectory(LogFolder);

        if (!File.Exists(CsvPath))
        {
            File.WriteAllText(CsvPath,
                "time;cpu_temp;cpu_max_temp;cpu_load;cpu_clock;cpu_power;cpu_voltage;cpu_fan_rpm;motherboard_temp;system_fan_rpm;gpu_temp;gpu_hotspot;gpu_memory_temp;gpu_load;gpu_memory_load;gpu_clock;gpu_memory_clock;gpu_mem_used;gpu_mem_total;gpu_fan_rpm;gpu_fan_percent;gpu_power;gpu_voltage;ram_percent" +
                Environment.NewLine,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }
    }

    public void WriteHardware(HardwareSnapshot snapshot, double ramPercent)
    {
        var line = string.Join(";",
            snapshot.Time.ToString("O"),
            Format(snapshot.CpuTemperature),
            Format(snapshot.CpuMaxCoreTemperature),
            Format(snapshot.CpuLoad),
            Format(snapshot.CpuClock),
            Format(snapshot.CpuPower),
            Format(snapshot.CpuVoltage),
            Format(snapshot.CpuFanRpm),
            Format(snapshot.MotherboardTemperature),
            Format(snapshot.SystemFanRpm),
            Format(snapshot.GpuTemperature),
            Format(snapshot.GpuHotSpotTemperature),
            Format(snapshot.GpuMemoryTemperature),
            Format(snapshot.GpuLoad),
            Format(snapshot.GpuMemoryLoad),
            Format(snapshot.GpuCoreClock),
            Format(snapshot.GpuMemoryClock),
            Format(snapshot.GpuMemoryUsed),
            Format(snapshot.GpuMemoryTotal),
            Format(snapshot.GpuFan),
            Format(snapshot.GpuFanPercent),
            Format(snapshot.GpuPower),
            Format(snapshot.GpuVoltage),
            Format(ramPercent));

        File.AppendAllText(CsvPath, line + Environment.NewLine, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    public void WriteAlert(AlertItem alert)
    {
        File.AppendAllText(AlertsPath,
            $"[{alert.Time:yyyy-MM-dd HH:mm:ss}] {alert.Title}: {alert.Message}{Environment.NewLine}",
            Encoding.UTF8);
    }

    public void OpenLogFolder()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = LogFolder,
            UseShellExecute = true
        });
    }

    private static string Format(double? value)
    {
        return value.HasValue ? value.Value.ToString("0.###", CultureInfo.InvariantCulture) : "";
    }

    private static string Format(float? value)
    {
        return value.HasValue ? value.Value.ToString("0.###", CultureInfo.InvariantCulture) : "";
    }
}
