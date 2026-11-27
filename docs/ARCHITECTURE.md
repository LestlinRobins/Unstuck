# Unstuck Architecture

## Overview
Unstuck follows a clean layered MVVM architecture separating UI, Windows platform integrations, and offline-testable diagnostic logic.

```text
Unstuck.App (WinUI 3 + MVVM + DI)
  ├── Unstuck.Platform.Windows (Windows NetworkInterface, WinRT Wi-Fi, Ping, DNS, Safe Actions)
  └── Unstuck.Core (Models, Interfaces, Engine, Rules-Based Interpreter, Reporting, Storage)
```

## Projects
- **`src/Unstuck.Core`**:
  - `Models/`: `DiagnosticResult`, `DiagnosticSession`, `Finding`, `TroubleshootingAction`, `NetworkSnapshot`.
  - `Interfaces/`: `IDiagnosticEngine`, `IAdapterProbe`, `IGatewayProbe`, `IDnsProbe`, `IInternetProbe`, `IHttpsProbe`, `IStabilityProbe`, `IRouteProbe`, `ITroubleshootingService`.
  - `Engine/`: `ConnectivityDiagnosticEngine` (layered pipeline with timeouts, cancellation, progress reporting, and downstream skip logic).
  - `Diagnosis/`: `RulesBasedDiagnosisInterpreter` (correlates multi-layer evidence into human-readable findings with calibrated confidence).
  - `Reporting/`: `DiagnosticReportGenerator` (Markdown & JSON export with sensitive-data redaction).
  - `Storage/`: `JsonHistoryService` and `JsonSettingsService`.
- **`src/Unstuck.Platform.Windows`**:
  - `Probes/`: `WindowsAdapterProbe`, `WindowsGatewayProbe`, `WindowsDnsProbe`, `WindowsInternetProbe`, `WindowsHttpsProbe`, `WindowsStabilityProbe`, `WindowsRouteProbe`.
  - `Troubleshooting/`: `WindowsTroubleshootingService` (allowlisted, reversible local actions).
- **`src/Unstuck.App`**:
  - Native WinUI 3 UI with `MicaBackdrop`, `NavigationView`, `ConnectionPathControl`, `ConsentDialogService`, and `ReportExportService`.
- **`src/Unstuck.Tests`**:
  - Offline xUnit test suite covering engine orchestration, diagnosis correlation, troubleshooting safety, report redaction, and JSON persistence.
