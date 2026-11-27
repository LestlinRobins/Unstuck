<div align="center">
  <img src="src/Unstuck.App/Assets/AppIcon.png" alt="Unstuck Icon" width="96" height="96" />
  <h1>Unstuck</h1>
  <p><strong>When your internet stops working, Unstuck helps you figure out why.</strong></p>

  <p>
    <a href="https://github.com/LestlinRobins/Unstuck/releases/latest">
      <img src="https://img.shields.io/badge/Download-Latest%20Release-0078D4?style=for-the-badge&logo=windows&logoColor=white" alt="Download Latest Release" />
    </a>
    <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" />
    <img src="https://img.shields.io/badge/UI-WinUI%203-0078D4?style=for-the-badge" alt="WinUI 3" />
    <img src="https://img.shields.io/badge/License-MIT-green?style=for-the-badge" alt="MIT License" />
  </p>
</div>

---

## Why Unstuck?

When your internet drops, Windows often says *"Connected, no internet"* without telling you **where** the problem actually is. Network tools either dump raw terminal logs or overwhelm you with technical jargon.

**Unstuck** is a native Windows 11 desktop utility built with **C#**, **.NET 10**, and **WinUI 3** that investigates your connection layer by layer, answers **"Is it just me?"**, explains findings in plain language, and guides you through safe, consent-based fixes.

---

## Download & Install

1. Go to the [**Latest Release**](https://github.com/LestlinRobins/Unstuck/releases/latest) on GitHub.
2. Download either:
   - **`UnstuckSetup.exe`** *(recommended)* — Run the installer to add Start Menu shortcuts and Windows *Installed apps* support.
   - **`Unstuck-0.1.0-win-x64.zip`** *(portable)* — Extract anywhere and run `Unstuck.App.exe` directly (no .NET runtime installation required).
3. *(If Windows SmartScreen appears on an unsigned open-source build, click **More info → Run anyway**.)*

---

## Key Features

- **Integrated "Is It Just Me?" Diagnosis** — Automatically correlates your PC, local network, router/gateway, DNS, and external services to tell you whether the issue is on your PC, your router, your ISP, or a specific website.
- **Visual Connection Path** — Watch each hop (`This PC` → `Local Network` → `Router` → `DNS` → `Internet`) update live as diagnostics run.
- **Safe, Consent-Gated Troubleshooting** — Explains what an action does before running it, asks for explicit confirmation, and re-tests automatically afterward. Never silently changes your DNS, proxy, or firewall.
- **Built-in Speed Test** — Native 240° speedometer gauge measuring latency, jitter, download, and upload throughput against Cloudflare's public edge.
- **Privacy-First & Report Redaction** — 100% local-first: no accounts, no telemetry, no cloud/AI dependency. Diagnostic reports automatically redact IPv4/IPv6 addresses, Wi-Fi SSIDs, and adapter names before sharing.
- **Native Windows 11 Experience** — Mica backdrop, Light/Dark/System themes, keyboard navigation, and progressive disclosure for advanced technical details.

---

## Architecture

| Project | Responsibility |
| :--- | :--- |
| [`Unstuck.Core`](src/Unstuck.Core) | Models, diagnostic pipeline, rules-based `IDiagnosisInterpreter`, report redactor, and local JSON storage |
| [`Unstuck.Platform.Windows`](src/Unstuck.Platform.Windows) | Windows-native adapter, WinRT Wi-Fi, ICMP gateway, DNS, captive portal, HTTPS/TLS, stability, and speed probes |
| [`Unstuck.App`](src/Unstuck.App) | Native WinUI 3 + Windows App SDK 1.7 desktop UI (MVVM + DI) |
| [`Unstuck.Tests`](src/Unstuck.Tests) | Offline xUnit test suite covering engine orchestration, diagnosis rules, safety, and redaction |

---

## Build & Run

**Prerequisites:** Windows 11 (or Windows 10 22H2+) and [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
# Run offline unit tests
dotnet test src/Unstuck.Tests/Unstuck.Tests.csproj

# Build & run the WinUI 3 app
dotnet build src/Unstuck.App/Unstuck.App.csproj -p:Platform=x64
dotnet run --project src/Unstuck.App/Unstuck.App.csproj -p:Platform=x64
```

---

## Documentation & Policies

- [Architecture Overview](docs/ARCHITECTURE.md)
- [Privacy Policy](PRIVACY.md)
- [Contributing Guide](CONTRIBUTING.md)
- [License (MIT)](LICENSE)
