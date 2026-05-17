using System.Diagnostics;
using HardesSystemMonitor.Models;

namespace HardesSystemMonitor.Services;

public sealed class ProcessMonitorService
{
    private readonly Dictionary<int, ProcessSample> _previous = new();

    public IReadOnlyList<ProcessMetric> GetTopProcesses(int count = 12)
    {
        var now = DateTime.UtcNow;
        var result = new List<ProcessMetric>();

        foreach (var process in Process.GetProcesses())
        {
            try
            {
                var pid = process.Id;
                var totalProcessorTime = process.TotalProcessorTime;
                var memory = process.WorkingSet64;
                var cpu = 0d;

                if (_previous.TryGetValue(pid, out var previous))
                {
                    var elapsedMs = Math.Max((now - previous.Time).TotalMilliseconds, 1);
                    var cpuMs = (totalProcessorTime - previous.TotalProcessorTime).TotalMilliseconds;
                    cpu = cpuMs / elapsedMs / Environment.ProcessorCount * 100.0;
                    cpu = Math.Clamp(cpu, 0, 100);
                }

                _previous[pid] = new ProcessSample(now, totalProcessorTime);

                result.Add(new ProcessMetric
                {
                    Name = process.ProcessName,
                    Pid = pid,
                    CpuPercent = cpu,
                    MemoryBytes = memory
                });
            }
            catch
            {
                // Access denied / process exited.
            }
            finally
            {
                process.Dispose();
            }
        }

        var activePids = result.Select(p => p.Pid).ToHashSet();
        foreach (var oldPid in _previous.Keys.Where(pid => !activePids.Contains(pid)).ToList())
            _previous.Remove(oldPid);

        return result
            .OrderByDescending(p => p.CpuPercent)
            .ThenByDescending(p => p.MemoryBytes)
            .Take(count)
            .ToList();
    }

    private readonly record struct ProcessSample(DateTime Time, TimeSpan TotalProcessorTime);
}
