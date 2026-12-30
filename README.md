# Benchmark Preflight

[![CI](https://github.com/dskryzhevskyi/benchmark-preflight/actions/workflows/ci.yml/badge.svg)](https://github.com/dskryzhevskyi/benchmark-preflight/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/dskryzhevskyi/benchmark-preflight)](https://github.com/dskryzhevskyi/benchmark-preflight/releases)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)
[![License](https://img.shields.io/github/license/dskryzhevskyi/benchmark-preflight)](LICENSE)

A read-only Windows CLI tool written in .NET 10 to check system readiness and environment consistency before running benchmarks.

## Installation

Download `BenchmarkPreflight.<version>.nupkg` from the [GitHub Releases](https://github.com/dskryzhevskyi/benchmark-preflight/releases) page into a local folder, then install it as a global .NET tool:

~~~powershell
dotnet tool install --global BenchmarkPreflight --add-source <path-to-folder>
~~~

Verify the installation:

~~~powershell
benchmark-preflight --help
~~~

To uninstall:

~~~powershell
dotnet tool uninstall --global BenchmarkPreflight
~~~

## Usage

~~~powershell
benchmark-preflight --help
benchmark-preflight check --duration 15 --config path\to\process-groups.json
~~~

By default, process groups are loaded from `process-groups.json` next to the executable (or from `--config` if specified). All checks are read-only and do not modify system settings.

## Building from Source

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

~~~powershell
git clone https://github.com/dskryzhevskyi/benchmark-preflight.git
cd benchmark-preflight
dotnet restore BenchmarkPreflight.slnx
dotnet build BenchmarkPreflight.slnx -c Release --no-restore
dotnet test tests/BenchmarkPreflight.Tests -c Release --no-build
~~~

## Security

Please report security vulnerabilities privately via GitHub **Private Vulnerability Reporting**. See [SECURITY.md](SECURITY.md) for details.

## License

This project is licensed under the terms of the [LICENSE](LICENSE) file.