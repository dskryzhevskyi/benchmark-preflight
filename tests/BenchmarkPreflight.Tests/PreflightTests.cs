using Xunit;

namespace BenchmarkPreflight.Tests;

public class PreflightTests
{
    private static readonly ProcessGroup[] TestGroups =
    [
        new("OneDrive", "Confirm sync status in the tray.", ["OneDrive"])
    ];

    [Fact]
    public void CpuTimeIncludesIdleInTotal() =>
        Assert.Equal(10d, new CpuTime(190, 300).BusySince(new CpuTime(100, 200)));

    [Fact]
    public void CounterResetIsUnknown() =>
        Assert.Null(new CpuTime(100, 200).BusySince(new CpuTime(110, 220)));

    [Fact]
    public void MissingCpuReadingIsNotAPass() =>
        Assert.Equal(Status.Indeterminate, Checks.Cpu(null, null, new()).Status);

    [Fact]
    public void AShortSpikeNeedsReview() =>
        Assert.Equal(Status.ReviewRequired, Checks.Cpu(2, 20, new()).Status);

    [Fact]
    public void SustainedLoadRequiresWaiting() =>
        Assert.Equal(Status.Defer, Checks.Cpu(6, 9, new()).Status);

    [Fact]
    public void LimitsAreInclusive() =>
        Assert.Equal(Status.Ok, Checks.Cpu(5, 15, new()).Status);

    [Fact]
    public void TemporaryBatteryUseIsDetected() =>
        Assert.Equal(Status.Defer, Checks.Power([true, false, true]).Status);

    [Fact]
    public void UnknownPowerModeNeedsReview() =>
        Assert.Equal(Status.Indeterminate, Checks.Mode(null).Status);

    [Fact]
    public void InputTickWrapStillCountsAsActivity() =>
        Assert.Equal(Status.ReviewRequired, Checks.Input(uint.MaxValue, 1).Status);

    [Fact]
    public void RunningClientDoesNotProveSynchronization()
    {
        var items = ProcessChecks.Compare([], [new App(1, "OneDrive", null)], 15, TestGroups);
        Assert.Equal(Status.ReviewRequired, items.Single(c => c.Name == "OneDrive").Status);
    }

    [Fact]
    public void DefenderCpuUsesOneCoreAsDenominator()
    {
        var items = ProcessChecks.Compare([new(1, "MsMpEng", 10)], [new(1, "MsMpEng", 11)], 10, []);
        Assert.Equal(Status.ReviewRequired, items.Single(c => c.Name == "Defender").Status);
    }

    [Fact]
    public void ExitedUpdaterIsUnknown()
    {
        var items = ProcessChecks.Compare([new(5, "TiWorker", 1)], [], 10, []);
        Assert.Equal(Status.Indeterminate, items.Single(c => c.Name == "Windows Update").Status);
    }

    [Fact]
    public void LoadGroupsRejectsMissingFile()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        Assert.Throws<FileNotFoundException>(() => ProcessChecks.LoadGroups(missing));
    }

    [Fact]
    public void LoadGroupsRejectsEmptyJson()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        File.WriteAllText(path, "[]");
        try
        {
            Assert.Throws<InvalidOperationException>(() => ProcessChecks.LoadGroups(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("--duration", "4")]
    [InlineData("--max-cpu", "NaN")]
    [InlineData("--max-peak", "101")]
    [InlineData("--invalid", "0")]
    public void InvalidOptionsFail(string name, string value) =>
        Assert.Throws<ArgumentException>(() => Options.Parse(["check", name, value]));

    [Fact]
    public void StrictModePromotesUnknown()
    {
        Check[] items = [Checks.Input(null, 3)];
        Assert.Equal(1, Checks.ExitCode(items, false));
        Assert.Equal(2, Checks.ExitCode(items, true));
    }

    [Fact]
    public void WindowsApiSmoke()
    {
        if (!OperatingSystem.IsWindows()) return;
        Assert.NotNull(WindowsApi.Cpu());
        _ = WindowsApi.OnAc();
        _ = WindowsApi.LastInput();
        _ = WindowsApi.AcMode();
    }
}