# Unstuck

> *"When your internet stops working, Unstuck helps you figure out why."*

Unstuck is an open-source, native Windows 11 network diagnostic companion built with **C#**, **.NET 10**, and **WinUI 3 (Windows App SDK)**. It investigates connectivity issues layer by layer, explains findings in plain language, and guides users through safe, consent-based troubleshooting—while offering full technical details for advanced users.

## Core Principles

- **Diagnose before recommending** — correlate evidence across adapter, gateway, DNS, internet, and HTTPS layers.
- **Explain, don't overwhelm** — human-readable summaries first, with progressive disclosure for technical details.
- **Privacy-first, local-first** — no accounts, no telemetry, no cloud/AI dependency, and sensitive-data redaction before report export.
- **Safe by default** — never silently alter network, DNS, proxy, or firewall settings without explicit user consent.

## Architecture

- `src/Unstuck.Core` — Platform-agnostic models, diagnostic pipeline interfaces, rules-based diagnosis engine, report formatter/redactor, and mock providers.
- `src/Unstuck.Platform.Windows` — Windows-native network, Wi-Fi, and safe troubleshooting implementations.
- `src/Unstuck.App` — Native WinUI 3 desktop application (MVVM, Mica backdrop, Fluent Design).
- `src/Unstuck.Tests` — Offline xUnit test suite for diagnostic logic and interpretation.

## Build & Run (CLI)

Prerequisites:
- Windows 11 (or Windows 10 22H2+)
- .NET 10 SDK (installed at `D:\dotnet` in this workspace)

```powershell
$env:DOTNET_ROOT = "D:\dotnet"
$env:PATH = "D:\dotnet;$env:PATH"
$env:NUGET_PACKAGES = "D:\.nuget\packages"

dotnet build Unstuck.sln -p:Platform=x64
dotnet test src/Unstuck.Tests/Unstuck.Tests.csproj
dotnet run --project src/Unstuck.App/Unstuck.App.csproj -p:Platform=x64
```

## Documentation

- [Project Plan](docs/PROJECT_PLAN.md)
- [Technical Decisions](docs/DECISIONS.md)
