# Unstuck — Project Plan

## Status Legend
- `[ ]` Not started
- `[/]` In progress
- `[x]` Completed

## Phase 0 — Research & Project Setup
- [x] Inspect Windows 11 environment, .NET SDKs, Visual Studio / Windows SDK availability
- [x] Install .NET 10 SDK (`10.0.404`) to `D:\dotnet` (off C: drive)
- [x] Initialize Git repository and `.gitignore`
- [x] Create solution (`Unstuck.slnx`), `Directory.Build.props`, and projects (`Unstuck.Core`, `Unstuck.Platform.Windows`, `Unstuck.App`, `Unstuck.Tests`)
- [x] Verify `dotnet build` and `dotnet test` pass on the skeleton
- [x] Document setup and build instructions in `README.md`

## Phase 1 — Design & UI Foundation (Simulated Data)
- [x] WinUI 3 `MainWindow` with Mica backdrop, custom title bar, and responsive sizing
- [x] `NavigationView` shell (Home, Diagnostics, Connection Details, History, Settings)
- [x] Home / Overview screen with `ConnectionPathControl` visual centerpiece (Device → Local Network → Gateway → DNS → Internet)
- [x] Interactive "Check my connection" flow with progressive diagnostic steps
- [x] Diagnostic Results & Findings experience (human-readable summary, evidence, expandable technical details)
- [x] Connection Details, History, and Settings views (Light / Dark / System theme switching)
- [x] Smooth native animations and accessibility labels

## Phase 2 — Core Connectivity Engine
- [x] Adapter discovery & active connection detection
- [x] Local IP / subnet / gateway inspection
- [x] Gateway reachability (ICMP)
- [x] Multi-domain DNS resolution checks
- [x] External internet connectivity & captive portal detection
- [x] HTTPS / TLS endpoint checks
- [x] Latency measurement with clear target explanation
- [x] Structured `DiagnosticResult`, `CancellationToken`, timeouts, and `IProgress<T>`

## Phase 3 — Diagnosis & Interpretation
- [x] Expand offline-testable rules-based diagnosis engine (`IDiagnosisInterpreter`)
- [x] Multi-signal correlation & edge-case handling (VPN/proxy, partial DNS, intermittent loss)
- [x] Confidence & uncertainty modeling
- [x] Comprehensive unit tests in `Unstuck.Tests`

## Phase 4 — Guided Troubleshooting
- [x] Safe guided troubleshooting flows (plain-language explanation, one step at a time)
- [x] Explicit user-consent dialogs before any system/network change
- [x] Distinction between informational steps, app-executed actions, and admin-required actions
- [x] Automatic re-test verification after action

## Phase 5 — Advanced Diagnostics
- [x] Windows Wi-Fi APIs (`WiFiAdapter` signal, SSID, band, permissions handling)
- [x] Packet loss / stability sampling (bounded, non-aggressive)
- [x] Optional route diagnostics with clear limitations
- [x] Advanced Mode progressive disclosure

## Phase 6 — History, Reports & Polish
- [x] Local JSON session persistence with retention, clear, and disable controls
- [x] Diagnostic report export (Clipboard, Markdown, JSON) with sensitive-data review & redaction
- [x] Accessibility pass (keyboard navigation, screen reader labels, high contrast, reduced motion)

## Phase 7 — Release
- [x] MSIX packaging manifest (`Package.appxmanifest`)
- [x] `README.md`, `docs/ARCHITECTURE.md`, `PRIVACY.md`, `LICENSE`, and `CONTRIBUTING.md`
