using System.Runtime.InteropServices;

namespace HardesSystemMonitor.Services;

public sealed class MemoryService
{
    public MemorySnapshot GetSnapshot()
    {
        var status = new MemoryStatusEx();
        status.dwLength = (uint)Marshal.SizeOf(typeof(MemoryStatusEx));

        if (!GlobalMemoryStatusEx(ref status))
            return new MemorySnapshot();

        var used = status.ullTotalPhys - status.ullAvailPhys;
        return new MemorySnapshot
        {
            TotalBytes = (long)status.ullTotalPhys,
            AvailableBytes = (long)status.ullAvailPhys,
            UsedBytes = (long)used,
            UsedPercent = status.dwMemoryLoad
        };
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }
}

public sealed class MemorySnapshot
{
    public long TotalBytes { get; init; }
    public long UsedBytes { get; init; }
    public long AvailableBytes { get; init; }
    public double UsedPercent { get; init; }
}
