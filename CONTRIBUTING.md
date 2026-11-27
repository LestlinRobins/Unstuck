# Contributing to Unstuck

Thank you for your interest in contributing to **Unstuck**!

## Development Prerequisites
- Windows 11 (or Windows 10 22H2+)
- .NET 10 SDK
- Optional for MSIX packaging: Windows 10/11 SDK (`MakeAppx.exe`)

## Building & Testing
```powershell
dotnet test src/Unstuck.Tests/Unstuck.Tests.csproj
dotnet build src/Unstuck.App/Unstuck.App.csproj -p:Platform=x64
dotnet run --project src/Unstuck.App/Unstuck.App.csproj -p:Platform=x64
```

## Architectural Guidelines
1. Keep platform-agnostic logic, models, and diagnosis rules in `Unstuck.Core` so they remain unit-testable offline.
2. Keep Windows-specific APIs and safe process invocations in `Unstuck.Platform.Windows`.
3. Never construct shell commands from untrusted input.
4. Never silently modify user network settings without explicit consent via `IConsentDialogService`.
5. Keep the UI native WinUI 3 XAML with MVVM (`CommunityToolkit.Mvvm`).
