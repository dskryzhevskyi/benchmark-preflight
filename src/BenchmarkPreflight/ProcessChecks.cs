using System.ComponentModel;
using System.Diagnostics;

namespace BenchmarkPreflight;

internal record App(int Id, string Name, double? CpuSeconds);

internal static class ProcessChecks
{
    private static readonly string[] Update = ["TiWorker", "TrustedInstaller", "MoUsoCoreWorker", "UsoClient", "SetupHost", "wuauclt"];
    private static readonly string[] Defender = ["MsMpEng", "MpCmdRun", "MsSense", "NisSrv"];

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
                        try { cpu = process.TotalProcessorTime.TotalSeconds; }
                        catch (Win32Exception) { /* Access denied. Keep the name and report unknown activity. */ }
                    }
                    apps.Add(new App(process.Id, name, cpu));
                }
                catch (InvalidOperationException) { /* The process exited during enumeration. */ }
            }
        }
        return apps;
    }

    private static bool Matches(string name, string[] group) => group.Contains(name, StringComparer.OrdinalIgnoreCase);

    internal static IEnumerable<Check> Compare(List<App> before, List<App> after, double seconds)
    {
        Check Presence(string label, string hint, params string[] names)
        {
            var found = after.Where(p => Matches(p.Name, names)).Select(p => p.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
            return found.Length == 0 ? new(label, Status.Ok, "No listed process at the final sample.")
                : new(label, Status.ReviewRequired, $"{string.Join(", ", found)}. {hint}");
        }

        yield return Presence("Browser", "Check background tabs.", "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "arc", "zen");
        yield return Presence("IDE", "Check indexing and builds.", "devenv", "rider64", "rider", "JetBrains.Rider", "Code", "Code - Insiders");
        yield return Presence("Docker/WSL", "Check containers and VMs.", "Docker Desktop", "com.docker.backend", "vmmemWSL", "vmmem", "wslhost", "wsl");
        yield return Presence("OneDrive", "Confirm sync status in the tray.", "OneDrive");
        yield return Presence("Diagnostics", "Check for attached tools.", "WinDbg", "WinDbgX", "vsdbg", "vsdebugconsole", "msvsmon", "dotnet-trace", "PerfView", "dotTrace");
        yield return Presence("Benchmarks", "Check for another run. A dotnet host may be unrelated.", "Net10", "Net11", "Net11C14", "EndpointMatching", "Runner", "dotnet");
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
        return new(label, cpu >= 5 ? Status.ReviewRequired : Status.Ok, $"Known processes used {cpu:F1}% of one logical CPU.");
    }
}
