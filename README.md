# Benchmark Preflight

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Windows](https://img.shields.io/badge/OS-Windows-0078D6?logo=windows&logoColor=white)
![Tests](https://img.shields.io/badge/tests-xUnit-512BD4)
![Dependencies](https://img.shields.io/badge/runtime%20deps-0-brightgreen)
![Read--only](https://img.shields.io/badge/mode-read--only-informational)
![Telemetry](https://img.shields.io/badge/telemetry-none-success)

A read-only Windows CLI for checking the environment before a performance benchmark (such as [BenchmarkDotNet](https://benchmarkdotnet.org/)). It samples CPU use, power and recent input, then reports background processes worth reviewing. It exits before you start the benchmark.

**Contents:** [Quick start](#quick-start) · [Install from source](#install-from-source) · [Options](#options) · [What the checks mean](#what-the-checks-mean) · [Exit codes](#exit-codes) · [Project structure](#project-structure) · [References & related tools](#references--related-tools)

## Quick start

Use the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and a regular Windows terminal. Run these commands from the repository root.

```powershell
dotnet build src/BenchmarkPreflight -c Release
dotnet test tests/BenchmarkPreflight.Tests -c Release
dotnet run --project src/BenchmarkPreflight -c Release --no-build -- check
```

Leave the keyboard and mouse idle for the sampling window. Run your benchmark separately after reviewing the report. The CLI does not stop applications, disable protection, change power settings or start a benchmark.

## Install from source

```powershell
dotnet pack src/BenchmarkPreflight -c Release -o ./artifacts
dotnet tool install --tool-path ./tools --add-source ./artifacts BenchmarkPreflight --version 0.1.0
.\tools\benchmark-preflight.exe check --duration 30
.\tools\benchmark-preflight.exe check --strict --json > preflight.json
$LASTEXITCODE
```

Installation is optional and uses standard [.NET CLI tool packaging](https://learn.microsoft.com/en-us/dotnet/core/tools/global-tools). The executable has no third-party runtime dependencies. The test project uses [xUnit](https://xunit.net/).

## Options

| Option | Default | Meaning |
|---|---|---|
| `--duration` | `15` | Sampling window in seconds, 5 to 300 |
| `--max-cpu` | `5` | Mean CPU usage threshold in percent |
| `--max-peak` | `15` | Highest one-second CPU usage threshold in percent |
| `--strict` | Off | Return `2` for `REVIEW` or `UNKNOWN` (see [Exit codes](#exit-codes)) |
| `--json` | Off | Emit a JSON report to stdout |

CPU thresholds are adjustable starting points. They do not establish benchmark validity.

## What the checks mean

- **Power** samples AC connectivity every second via [`GetSystemPowerStatus`](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getsystempowerstatus). Battery use triggers `WAIT`. The AC mode check reads the configured Windows performance preference when the API is available. It cannot confirm sustained clock speed or rule out throttling.
- **CPU** uses differences in Windows idle and total processor time via [`GetSystemTimes`](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-getsystemtimes). The peak is the highest interval average. A busy core can be hidden by a low aggregate. On machines with more than 64 logical processors, `GetSystemTimes` may cover only the calling thread’s [processor group](https://learn.microsoft.com/en-us/windows/win32/procthread/processor-groups).
- **Input** compares timestamps from the current Windows session using [`GetLastInputInfo`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getlastinputinfo). The tool records no keystrokes or pointer coordinates.
- **Applications** checks known names at the end of sampling. A running browser, IDE, VM, OneDrive client, diagnostic tool or .NET host prompts review. Process names alone cannot determine sync state, debugger attachment or whether another benchmark is running.
- **Windows Update and Defender** compare CPU time of selected processes at both endpoints. Combined activity of at least 5% of one logical CPU prompts review. Inaccessible counters or a changing process set yield `UNKNOWN`. Short-lived work and other antivirus products can go undetected. Confirm scan and update status manually.

## Exit codes

| Code | Meaning |
|---|---|
| `0` | All checks passed |
| `1` | Review warnings or unavailable data |
| `2` | Wait and repeat, or strict mode flagged a warning |
| `3` | Invalid options, unsupported OS or sampling error |

A nonzero code can be used to hold a local benchmark run. JSON includes matched process names, OS information and timings. No telemetry is sent.

## Project structure

```text
benchmark-preflight/
├── BenchmarkPreflight.slnx
├── README.md
├── src/BenchmarkPreflight/
│   ├── BenchmarkPreflight.csproj      # .NET 10 tool package
│   ├── Program.cs                     # Sampling loop, console and JSON output
│   ├── Options.cs                     # Command-line arguments
│   ├── Checks.cs                      # CPU, power, input and exit rules
│   ├── ProcessChecks.cs               # Process snapshots and CPU deltas
│   └── WindowsApi.cs                  # Native Windows calls
└── tests/BenchmarkPreflight.Tests/
    ├── BenchmarkPreflight.Tests.csproj
    └── PreflightTests.cs              # Rule tests and Windows API smoke check
```

Direct file links: [Program.cs](src/BenchmarkPreflight/Program.cs) · [Options.cs](src/BenchmarkPreflight/Options.cs) · [Checks.cs](src/BenchmarkPreflight/Checks.cs) · [ProcessChecks.cs](src/BenchmarkPreflight/ProcessChecks.cs) · [WindowsApi.cs](src/BenchmarkPreflight/WindowsApi.cs) · [PreflightTests.cs](tests/BenchmarkPreflight.Tests/PreflightTests.cs)

The decision rules can be tested on other operating systems. Live sampling and the native smoke check require Windows.

## References & related tools

- **Windows APIs**
  - [`GetSystemTimes`](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-getsystemtimes) — aggregate CPU idle/kernel/user time sampling
  - [`GetLastInputInfo`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getlastinputinfo) — session idle timestamp (no keystrokes or coordinates)
  - [`GetSystemPowerStatus`](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getsystempowerstatus) — AC/battery status detection
  - [Processor Groups](https://learn.microsoft.com/en-us/windows/win32/procthread/processor-groups) — behavior on machines with more than 64 logical processors
- **.NET benchmarking ecosystem**
  - [BenchmarkDotNet](https://benchmarkdotnet.org/) — standard .NET microbenchmarking library (run separately after preflight)
  - [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) & [.NET CLI tools](https://learn.microsoft.com/en-us/dotnet/core/tools/global-tools) — packaging and local tool installation
  - [xUnit](https://xunit.net/) — test runner used for the decision-rule suite

## Author & related projects

- Built by [Dmytro Skryzhevskyi](https://skryzhevskyi.com) · [GitHub](https://github.com/dskryzhevskyi) · [LinkedIn](https://www.linkedin.com/in/dskryzhevskyi/) · [X](https://x.com/dskryzhevskyi)
- Technical articles & notes: [skrz.pro](https://skrz.pro)