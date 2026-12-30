using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;

namespace BenchmarkPreflight;

internal record App(int Id, string Name, double? CpuSeconds);

internal sealed record ProcessGroup(string Label, string Hint, string[] Processes);

internal static class ProcessChecks
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly string[] Update =
        ["TiWorker", "TrustedInstaller", "MoUsoCoreWorker", "UsoClient", "SetupHost", "wuauclt"];

    private static readonly string[] Defender = ["MsMpEng", "MpCmdRun", "MsSense", "NisSrv"];

    internal static ProcessGroup[] LoadGroups(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Config file not found: {path}", path);

        var json = File.ReadAllText(path);
        var groups = JsonSerializer.Deserialize<ProcessGroup[]>(json, JsonOptions);

        if (groups is null || groups.Length == 0)
            throw new InvalidOperationException("Process groups configuration is empty.");

        foreach (var group in groups)
        {
            if (string.IsNullOrWhiteSpace(group.Label) || group.Processes is not { Length: > 0 })
                throw new InvalidOperationException($"Invalid process group entry: '{group.Label}'.");
        }

        return groups;
    }

    internal static List<App> Snapshot()
    {
        List<App> apps = [];
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.Id == Environment.ProcessId) continue;
                try
                {
                    string name = process.ProcessName;
                    double? cpu = null;
                    if (Matches(name, Update) || Matches(name, Defender))
                    {
                        try
                        {
                            cpu = process.TotalProcessorTime.TotalSeconds;
                        }
                        catch (Win32Exception)
                        {
                            /* Access denied. Keep the name and report unknown activity. */
                        }
                    }

                    apps.Add(new App(process.Id, name, cpu));
                }
                catch (InvalidOperationException)
                {
                    /* The process exited during enumeration. */
                }
            }
        }

        return apps;
    }

    private static bool Matches(string name, string[] group) => group.Contains(name, StringComparer.OrdinalIgnoreCase);

    internal static IEnumerable<Check> Compare(
        List<App> before,
        List<App> after,
        double seconds,
        IReadOnlyList<ProcessGroup> groups)
    {
        Check Presence(ProcessGroup group)
        {
            var found = after
                .Where(p => Matches(p.Name, group.Processes))
                .Select(p => p.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order()
                .ToArray();

            return found.Length == 0
                ? new(group.Label, Status.Ok, "No listed process at the final sample.")
                : new(group.Label, Status.ReviewRequired, $"{string.Join(", ", found)}. {group.Hint}");
        }

        foreach (var group in groups)
            yield return Presence(group);

        yield return Activity("Windows Update", Update, before, after, seconds);
        yield return Activity("Defender", Defender, before, after, seconds);
    }

    private static Check Activity(string label, string[] names, List<App> before, List<App> after, double seconds)
    {
        var initial = before.Where(p => Matches(p.Name, names)).ToDictionary(p => p.Id);
        double total = 0;
        foreach (var app in after.Where(p => Matches(p.Name, names)))
        {
            if (!initial.Remove(app.Id, out var old) || old.Name != app.Name ||
                old.CpuSeconds is not double start || app.CpuSeconds is not double end || end < start)
                return new(label, Status.Indeterminate, "Process changed or CPU time unavailable.");
            total += end - start;
        }

        if (initial.Count > 0) return new(label, Status.Indeterminate, "Process exited during sampling.");
        double cpu = 100 * total / seconds;
        return new(label, cpu >= 5 ? Status.ReviewRequired : Status.Ok,
            $"Known processes used {cpu:F1}% of one logical CPU.");
    }
}