using BenchmarkPreflight;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length == 0 || args[0] is "--help" or "-h")
{
    Console.WriteLine("""
                      Benchmark Preflight 0.1.0 | Windows
                      benchmark-preflight check [--duration 15] [--max-cpu 5] [--max-peak 15] [--strict] [--json] [--config path]
                      Exit codes: 0 pass, 1 review, 2 wait, 3 error. Strict promotes review and unknown to exit 2.
                      """);
    return 0;
}

try
{
    var options = Options.Parse(args);
    if (!OperatingSystem.IsWindows())
        throw new PlatformNotSupportedException("Windows is required for live sampling.");

    var configPath = options.Config ?? Path.Combine(AppContext.BaseDirectory, "process-groups.json");
    var groups = ProcessChecks.LoadGroups(configPath);

    if (!options.Json)
        Console.Error.WriteLine($"Sampling for {options.Duration} s. Leave the keyboard and mouse idle.");

    var before = ProcessChecks.Snapshot();
    var timer = Stopwatch.StartNew();
    var startInput = WindowsApi.LastInput();
    var power = new bool?[options.Duration + 1];
    var samples = new CpuTime?[options.Duration + 1];
    for (int i = 0; i < samples.Length; i++)
    {
        if (i > 0) Thread.Sleep(1000);
        samples[i] = WindowsApi.Cpu();
        power[i] = WindowsApi.OnAc();
    }

    var endInput = WindowsApi.LastInput();
    var seconds = timer.Elapsed.TotalSeconds;
    var after = ProcessChecks.Snapshot();

    double? mean = null, peak = null;
    if (samples.All(s => s.HasValue))
    {
        var times = samples.Select(s => s.GetValueOrDefault()).ToArray();
        mean = times[^1].BusySince(times[0]);
        var loads = times.Skip(1).Zip(times, (current, previous) => current.BusySince(previous)).ToArray();
        if (loads.All(x => x.HasValue)) peak = loads.Max();
    }

    Check[] checks =
    [
        Checks.Power(power), Checks.Mode(WindowsApi.AcMode()), Checks.Cpu(mean, peak, options),
        Checks.Input(startInput, endInput), .. ProcessChecks.Compare(before, after, seconds, groups)
    ];
    int exit = Checks.ExitCode(checks, options.Strict);
    const string manual =
        "Confirm update, sync and scan status. Keep protection enabled. Run without other benchmarks or a debugger.";
    if (options.Json)
    {
        var format = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        format.Converters.Add(new JsonStringEnumConverter());
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            version = "0.1.0", utc = DateTimeOffset.UtcNow, os = RuntimeInformation.OSDescription,
            logicalProcessors = Environment.ProcessorCount, seconds, meanCpuPercent = mean,
            peakCpuPercent = peak, options, checks, manual, exitCode = exit
        }, format));
    }
    else
    {
        foreach (var check in checks)
            Console.WriteLine($"[{check.Status.ToString().ToUpperInvariant(),-7}] {check.Name,-15} {check.Detail}");
        Console.WriteLine(manual);
        Console.WriteLine(exit switch
        {
            0 => "READY TO BENCHMARK",
            1 => "RUN WITH CAUTION",
            2 => "HOLD BENCHMARK",
            _ => throw new InvalidOperationException($"Unexpected exit code: {exit}")
        });
    }

    return exit;
}
catch (Exception error)
{
    if (args.Contains("--json"))
        Console.WriteLine(JsonSerializer.Serialize(new { error = error.Message, exitCode = 3 }));
    else Console.Error.WriteLine(error.Message);
    return 3;
}