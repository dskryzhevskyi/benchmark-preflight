using System.Runtime.InteropServices;

namespace BenchmarkPreflight;

internal static class WindowsApi
{
    [StructLayout(LayoutKind.Sequential)]
    private struct InputInfo { public uint Size, Tick; }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus
    {
        public byte Ac, Flags, Percent, Saver;
        public uint Life, Full;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref InputInfo info);
    [DllImport("kernel32.dll")]
    private static extern bool GetSystemPowerStatus(out PowerStatus status);
    [DllImport("powrprof.dll")]
    private static extern uint PowerGetUserConfiguredACPowerMode(out Guid mode);

    internal static CpuTime? Cpu() =>
        GetSystemTimes(out var idle, out var kernel, out var user)
            ? new CpuTime(idle, kernel + user) : null;

    internal static uint? LastInput()
    {
        var info = new InputInfo { Size = (uint)Marshal.SizeOf<InputInfo>() };
        return GetLastInputInfo(ref info) ? info.Tick : null;
    }

    internal static bool? OnAc() =>
        GetSystemPowerStatus(out var s) ? s.Ac switch { 0 => false, 1 => true, _ => null } : null;

    internal static Guid? AcMode()
    {
        try { return PowerGetUserConfiguredACPowerMode(out var mode) == 0 ? mode : null; }
        catch (EntryPointNotFoundException) { return null; }
    }
}
