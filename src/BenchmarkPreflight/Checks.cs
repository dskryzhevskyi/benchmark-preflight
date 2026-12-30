namespace BenchmarkPreflight;

internal enum Status
{
    Ok,
    ReviewRequired,
    Defer,
    Indeterminate
}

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
        if (readings.Contains(false)) return new("Power", Status.Defer, "Battery use detected. Connect AC and repeat.");
        if (readings.Length == 0 || readings.Contains(null))
            return new("Power", Status.Indeterminate, "AC status unavailable.");
        return new("Power", Status.Ok, "AC connected at every sample.");
    }

    internal static Check Mode(Guid? mode) => mode switch
    {
        null => new("AC mode", Status.Indeterminate, "Check the Windows power mode manually."),
        _ when mode == Performance => new("AC mode", Status.Ok, "Best performance configured for AC."),
        _ => new("AC mode", Status.ReviewRequired, $"Confirm the selected AC mode ({mode}).")
    };

    internal static Check Input(uint? start, uint? end) =>
        start == null || end == null ? new("Input", Status.Indeterminate, "Last input time unavailable.") :
        start == end ? new("Input", Status.Ok, "No new input in this session.") :
        new("Input", Status.ReviewRequired, "Input detected. Repeat without touching the mouse or keyboard.");

    internal static Check Cpu(double? mean, double? peak, Options limits)
    {
        if (mean == null || peak == null)
            return new("CPU", Status.Indeterminate, "Missing or inconsistent CPU sample.");
        var state = mean > limits.MaxCpu ? Status.Defer : peak > limits.MaxPeak ? Status.ReviewRequired : Status.Ok;
        return new("CPU", state, $"Mean {mean:F1}%, peak {peak:F1}% (limits {limits.MaxCpu}% and {limits.MaxPeak}%).");
    }

    internal static int ExitCode(IEnumerable<Check> checks, bool strict)
    {
        if (checks.Any(c => c.Status == Status.Defer)) return 2;
        if (checks.All(c => c.Status == Status.Ok)) return 0;
        return strict ? 2 : 1;
    }
}