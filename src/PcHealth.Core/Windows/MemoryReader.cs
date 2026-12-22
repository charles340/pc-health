using System.ComponentModel;
using System.Runtime.InteropServices;
using PcHealth.Core.Readings;

namespace PcHealth.Core.Windows;

/// <summary>Asks Windows how much memory is installed and how much is free.</summary>
internal static class MemoryReader
{
    public static MemoryReading Read()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        return new MemoryReading((long)status.TotalPhysical, (long)status.AvailablePhysical);
    }

    // The layout of MEMORYSTATUSEX in the Windows SDK. Only the two physical
    // memory fields are used, but the call needs the whole structure.
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx status);
}
