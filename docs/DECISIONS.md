# Technical Decision Log

## TD-001: .NET 10 SDK Installed on D:\ Drive
- **Date:** 2026-11-27
- **Context:** No .NET SDK was pre-installed on the machine (`dotnet --info` showed only .NET 8.0.20 runtime). User requested no SDK installation on `C:\`.
- **Decision:** Install .NET 10.0 SDK (`10.0.404`) to `D:\dotnet` using Microsoft's official `dotnet-install.ps1` and configure NuGet cache at `D:\.nuget\packages`.
- **Consequences:** Build scripts and commands should invoke `D:\dotnet\dotnet.exe` (or set `DOTNET_ROOT=D:\dotnet` and prepend `D:\dotnet` to `PATH`) and set `NUGET_PACKAGES=D:\.nuget\packages` so `C:\` is not used.

## TD-002: WinUI 3 + Windows App SDK (Unpackaged for Dev, MSIX for Release)
- **Date:** 2026-11-27
- **Context:** Visual Studio IDE and standalone Windows Kits (`Windows Kits\10\Include`) are not installed.
- **Decision:** Use `Microsoft.WindowsAppSDK` and `Microsoft.Windows.SDK.BuildTools` via NuGet with `net10.0-windows10.0.22621.0` and `<WindowsPackageType>None</WindowsPackageType>` during development so `dotnet build` and `dotnet run` work cleanly without Visual Studio. Defer MSIX packaging (`MakeAppx.exe`) to Phase 7.
- **Consequences:** Rapid CLI build/run iteration while remaining 100% native WinUI 3 XAML.

## TD-003: Layered Architecture (`Core` / `Platform.Windows` / `App` / `Tests`)
- **Date:** 2026-11-27
- **Context:** Diagnostic logic and rules-based interpretation must be unit-testable offline without UI or live network access.
- **Decision:** Separate pure models, interfaces, diagnosis rules, and report formatting into `Unstuck.Core`; Windows-specific networking/Wi-Fi/troubleshooting into `Unstuck.Platform.Windows`; WinUI 3 views/ViewModels into `Unstuck.App`; and xUnit tests into `Unstuck.Tests`.
