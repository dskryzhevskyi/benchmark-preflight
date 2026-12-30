using System.Globalization;

namespace BenchmarkPreflight;

internal sealed record Options(
    int Duration = 15,
    double MaxCpu = 5,
    double MaxPeak = 15,
    bool Json = false,
    bool Strict = false,
    string? Config = null)
{
    internal static Options Parse(string[] args)
    {
        if (args.Length == 0 || args[0] != "check")
            throw new ArgumentException("Expected 'check'. See --help.");

        var options = new Options();
        for (int i = 1; i < args.Length; i++)
        {
            string flag = args[i];
            string Next() => ++i < args.Length ? args[i] : throw new ArgumentException($"Missing value for {flag}.");
            options = flag switch
            {
                "--json" => options with { Json = true },
                "--strict" => options with { Strict = true },
                "--duration" => options with { Duration = int.Parse(Next(), CultureInfo.InvariantCulture) },
                "--max-cpu" => options with { MaxCpu = double.Parse(Next(), NumberStyles.Float, CultureInfo.InvariantCulture) },
                "--max-peak" => options with { MaxPeak = double.Parse(Next(), NumberStyles.Float, CultureInfo.InvariantCulture) },
                "--config" => options with { Config = Next() },
                _ => throw new ArgumentException($"Unknown option: {flag}")
            };
        }
        if (options.Duration is < 5 or > 300)
            throw new ArgumentException("Duration must be between 5 and 300 seconds.");
        if (!(options.MaxCpu is > 0 and <= 100 && options.MaxPeak is > 0 and <= 100))
            throw new ArgumentException("CPU limits must be greater than 0 and at most 100.");
        return options;
    }
}
