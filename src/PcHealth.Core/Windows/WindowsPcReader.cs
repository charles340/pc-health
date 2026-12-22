using PcHealth.Core.Readings;

namespace PcHealth.Core.Windows;

/// <summary>Reads the PC the app is running on. It only reads and never changes anything.</summary>
public sealed class WindowsPcReader : IPcReader
{
    public IReadOnlyList<DriveReading> ReadDrives()
    {
        var drives = new List<DriveReading>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            // Fixed leaves out USB sticks, network shares and DVD drives.
            if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                continue;
            try
            {
                drives.Add(new DriveReading(drive.Name.TrimEnd('\\'), drive.TotalSize, drive.TotalFreeSpace));
            }
            catch (IOException)
            {
                // The disk went away between listing and reading it. Skip it.
            }
            catch (UnauthorizedAccessException)
            {
                // Windows refused access to this disk. The others still count.
            }
        }
        return drives;
    }

    public MemoryReading ReadMemory() => MemoryReader.Read();

    public TimeSpan ReadUptime() => TimeSpan.FromMilliseconds(Environment.TickCount64);

    public Task<NetworkReading> ReadNetworkAsync(CancellationToken cancel) => NetworkReader.ReadAsync(cancel);

    public IReadOnlyList<CriticalEvent> ReadCriticalEvents(TimeSpan period) => SystemEventReader.Read(period);

    public IReadOnlyList<PhysicalDiskReading> ReadPhysicalDisks() => PhysicalDiskReader.Read();

    public string ReadWindowsVersion() => WindowsVersionReader.Read();
}
