using LibreHardwareMonitor.Hardware;
using HardesSystemMonitor.Models;

namespace HardesSystemMonitor.Services;

public sealed class HardwareMonitorService : IDisposable
{
    private readonly Computer _computer;
    private readonly object _sync = new();

    public HardwareMonitorService()
    {
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
            IsMotherboardEnabled = true,
            IsStorageEnabled = true,
            IsNetworkEnabled = true,
            IsControllerEnabled = true
        };

        _computer.Open();
    }

    public HardwareSnapshot GetSnapshot()
    {
        lock (_sync)
        {
            foreach (var hardware in _computer.Hardware)
                UpdateHardwareRecursive(hardware);

            var cpuSensors = _computer.Hardware
                .Where(h => h.HardwareType == HardwareType.Cpu)
                .SelectMany(GetAllSensors)
                .ToList();

            var gpuSensors = _computer.Hardware
                .Where(h => h.HardwareType == HardwareType.GpuAmd ||
                            h.HardwareType == HardwareType.GpuNvidia ||
                            h.HardwareType == HardwareType.GpuIntel)
                .SelectMany(GetAllSensors)
                .ToList();

            var motherboardSensors = _computer.Hardware
                .Where(h => h.HardwareType == HardwareType.Motherboard)
                .SelectMany(GetAllSensors)
                .ToList();

            var storageTemps = _computer.Hardware
                .Where(h => h.HardwareType == HardwareType.Storage)
                .Select(h => new StorageTemperature
                {
                    Name = h.Name,
                    Temperature = AverageValue(GetAllSensors(h)
                        .Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue))
                })
                .ToList();

            return new HardwareSnapshot
            {
                Time = DateTime.Now,

                CpuTemperature = FindByName(cpuSensors, SensorType.Temperature, ["CPU Package", "Package", "Tctl", "Tdie"])
                                 ?? AverageValue(cpuSensors.Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue)),
                CpuMaxCoreTemperature = MaxValue(cpuSensors.Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue)),
                CpuLoad = FindLoad(cpuSensors, "CPU Total") ?? AverageValue(cpuSensors.Where(s => s.SensorType == SensorType.Load && s.Value.HasValue)),
                CpuClock = AverageValue(cpuSensors.Where(s => s.SensorType == SensorType.Clock && s.Value.HasValue)),
                CpuPower = FindByName(cpuSensors, SensorType.Power, ["Package", "CPU Package", "Total"]),
                CpuVoltage = FindByName(cpuSensors, SensorType.Voltage, ["CPU Core", "Core", "VCore", "VID"])
                             ?? AverageValue(cpuSensors.Where(s => s.SensorType == SensorType.Voltage && s.Value.HasValue)),
                CpuFanRpm = FindByName(motherboardSensors, SensorType.Fan, ["CPU", "Processor"]),

                MotherboardTemperature = FindByName(motherboardSensors, SensorType.Temperature, ["Motherboard", "Mainboard", "System", "Chipset"])
                                         ?? AverageValue(motherboardSensors.Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue)),
                SystemFanRpm = FindByName(motherboardSensors, SensorType.Fan, ["System", "Chassis", "Case"])
                               ?? AverageValue(motherboardSensors.Where(s => s.SensorType == SensorType.Fan && s.Value.HasValue)),

                GpuTemperature = FindByName(gpuSensors, SensorType.Temperature, ["GPU Core", "Core"])
                                 ?? AverageValue(gpuSensors.Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue)),
                GpuHotSpotTemperature = FindByName(gpuSensors, SensorType.Temperature, ["Hot Spot", "Hotspot", "Junction"]),
                GpuMemoryTemperature = FindByName(gpuSensors, SensorType.Temperature, ["Memory Junction", "Memory", "VRAM"]),
                GpuLoad = FindByName(gpuSensors, SensorType.Load, ["GPU Core", "Core", "D3D 3D"])
                          ?? AverageValue(gpuSensors.Where(s => s.SensorType == SensorType.Load && s.Value.HasValue)),
                GpuMemoryLoad = FindByName(gpuSensors, SensorType.Load, ["Memory Controller", "GPU Memory", "VRAM"]),
                GpuCoreClock = FindByName(gpuSensors, SensorType.Clock, ["GPU Core", "Core"]),
                GpuMemoryClock = FindByName(gpuSensors, SensorType.Clock, ["GPU Memory", "Memory"]),
                GpuMemoryUsed = FindAnyName(gpuSensors, ["GPU Memory Used", "Dedicated Memory Used", "Memory Used"]),
                GpuMemoryTotal = FindAnyName(gpuSensors, ["GPU Memory Total", "Dedicated Memory Total", "Memory Total"]),
                GpuFan = FindByName(gpuSensors, SensorType.Fan, ["GPU Fan", "Fan"]),
                GpuFanPercent = FindByName(gpuSensors, SensorType.Control, ["GPU Fan", "Fan"]),
                GpuPower = FindByName(gpuSensors, SensorType.Power, ["GPU Power", "Total", "Package"]),
                GpuVoltage = FindByName(gpuSensors, SensorType.Voltage, ["GPU Core", "Core", "GPU"]),

                StorageTemperatures = storageTemps
            };
        }
    }

    private static void UpdateHardwareRecursive(IHardware hardware)
    {
        hardware.Update();

        foreach (var subHardware in hardware.SubHardware)
            UpdateHardwareRecursive(subHardware);
    }

    private static IEnumerable<ISensor> GetAllSensors(IHardware hardware)
    {
        foreach (var sensor in hardware.Sensors)
            yield return sensor;

        foreach (var subHardware in hardware.SubHardware)
        {
            foreach (var sensor in GetAllSensors(subHardware))
                yield return sensor;
        }
    }

    private static float? AverageValue(IEnumerable<ISensor> sensors)
    {
        var values = sensors
            .Where(s => s.Value.HasValue)
            .Select(s => s.Value!.Value)
            .ToArray();

        return values.Length == 0 ? null : values.Average();
    }

    private static float? MaxValue(IEnumerable<ISensor> sensors)
    {
        var values = sensors
            .Where(s => s.Value.HasValue)
            .Select(s => s.Value!.Value)
            .ToArray();

        return values.Length == 0 ? null : values.Max();
    }

    private static float? FindLoad(IEnumerable<ISensor> sensors, string name)
    {
        return sensors
            .Where(s => s.SensorType == SensorType.Load && s.Value.HasValue)
            .FirstOrDefault(s => s.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
            ?.Value;
    }

    private static float? FindByName(IEnumerable<ISensor> sensors, SensorType type, string[] names)
    {
        return sensors
            .Where(s => s.SensorType == type && s.Value.HasValue)
            .FirstOrDefault(s => names.Any(n => s.Name.Contains(n, StringComparison.OrdinalIgnoreCase)))
            ?.Value;
    }

    private static float? FindAnyName(IEnumerable<ISensor> sensors, string[] names)
    {
        return sensors
            .Where(s => s.Value.HasValue)
            .FirstOrDefault(s => names.Any(n => s.Name.Contains(n, StringComparison.OrdinalIgnoreCase)))
            ?.Value;
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _computer.Close();
        }
    }
}
