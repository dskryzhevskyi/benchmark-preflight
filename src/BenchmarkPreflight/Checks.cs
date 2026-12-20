namespace BenchmarkPreflight;

internal enum Status { Pass, Review, Wait, Unknown }
internal record Check(string Name, Status Status, string Detail);
internal readonly record struct CpuTime(long Idle, long Total)
{
    // GetSystemTimes includes idle ticks in kernel time.
    internal double? BusySince(CpuTime previous)
    {
        long total = Total - previous.Total, idle = Idle - previous.Idle;
        return total > 0 && idle >= 0 && idle <= total ? 100.0 * (total - idle) / total : null;
    }
}

internal static class Checks
{
    private static readonly Guid Performance = new("ded574b5-45a0-4f42-8737-46345c09c238");

    internal static Check Power(bool?[] readings)
    {
        if (readings.Contains(false)) return new("Power", Status.Wait, "Battery use detected. Connect AC and repeat.");
        if (readings.Length == 0 || readings.Contains(null)) return new("Power", Status.Unknown, "AC status unavailable.");
        return new("Power", Status.Pass, "AC connected at every sample.");
    }

    internal static Check Mode(Guid? mode) => mode switch
    {
        null => new("AC mode", Status.Unknown, "Check the Windows power mode manually."),
        _ when mode == Performance => new("AC mode", Status.Pass, "Best performance configured for AC."),
        _ => new("AC mode", Status.Review, $"Confirm the selected AC mode ({mode}).")
    };

    internal static Check Input(uint? start, uint? end) =>
        start == null || end == null ? new("Input", Status.Unknown, "Last input time unavailable.") :
        start == end ? new("Input", Status.Pass, "No new input in this session.") :
        new("Input", Status.Review, "Input detected. Repeat without touching the mouse or keyboard.");

    internal static Check Cpu(double? mean, double? peak, Options limits)
    {
        if (mean == null || peak == null) return new("CPU", Status.Unknown, "Missing or inconsistent CPU sample.");
        var state = mean > limits.MaxCpu ? Status.Wait : peak > limits.MaxPeak ? Status.Review : Status.Pass;
        return new("CPU", state, $"Mean {mean:F1}%, peak {peak:F1}% (limits {limits.MaxCpu}% and {limits.MaxPeak}%).");
    }

    internal static int ExitCode(IEnumerable<Check> checks, bool strict)
    {
        if (checks.Any(c => c.Status == Status.Wait)) return 2;
        if (checks.All(c => c.Status == Status.Pass)) return 0;
        return strict ? 2 : 1;
    }
}
