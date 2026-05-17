namespace HardesSystemMonitor.Models;

public sealed class HardwareSnapshot
{
    public DateTime Time { get; init; } = DateTime.Now;

    public float? CpuTemperature { get; init; }
    public float? CpuMaxCoreTemperature { get; init; }
    public float? CpuLoad { get; init; }
    public float? CpuClock { get; init; }
    public float? CpuPower { get; init; }
    public float? CpuVoltage { get; init; }
    public float? CpuFanRpm { get; init; }

    public float? MotherboardTemperature { get; init; }
    public float? SystemFanRpm { get; init; }

    public float? GpuTemperature { get; init; }
    public float? GpuHotSpotTemperature { get; init; }
    public float? GpuMemoryTemperature { get; init; }
    public float? GpuLoad { get; init; }
    public float? GpuMemoryLoad { get; init; }
    public float? GpuCoreClock { get; init; }
    public float? GpuMemoryClock { get; init; }
    public float? GpuMemoryUsed { get; init; }
    public float? GpuMemoryTotal { get; init; }
    public float? GpuFan { get; init; }
    public float? GpuFanPercent { get; init; }
    public float? GpuPower { get; init; }
    public float? GpuVoltage { get; init; }

    public IReadOnlyList<StorageTemperature> StorageTemperatures { get; init; } = Array.Empty<StorageTemperature>();
}

public sealed class StorageTemperature
{
    public string Name { get; init; } = "";
    public float? Temperature { get; init; }
}
