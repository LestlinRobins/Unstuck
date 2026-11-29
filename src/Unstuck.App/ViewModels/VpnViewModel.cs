using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Unstuck.App.Services;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;

namespace Unstuck.App.ViewModels;

public sealed partial class VpnViewModel : ObservableObject
{
    private readonly IVpnInspectionService _vpnService;
    private readonly IConsentDialogService _consentDialog;

    public ObservableCollection<VpnAdapterInfo> Adapters { get; } = [];

    [ObservableProperty]
    private string _vpnStatusText = "—";

    [ObservableProperty]
    private string _providerText = "None";

    [ObservableProperty]
    private string _proxyStatusText = "—";

    [ObservableProperty]
    private string _exitIpText = "Not checked";

    [ObservableProperty]
    private string _warpTraceText = "—";

    [ObservableProperty]
    private bool _hasAdapters;

    [ObservableProperty]
    private bool _isCheckingExit;

    [ObservableProperty]
    private bool _isWarpInstalled;

    [ObservableProperty]
    private bool _isWarpConnected;

    [ObservableProperty]
    private string _warpControlStatusText = "Checking…";

    [ObservableProperty]
    private string _warpButtonText = "Connect WARP";

    public VpnViewModel(IVpnInspectionService vpnService, IConsentDialogService consentDialog)
    {
        _vpnService = vpnService;
        _consentDialog = consentDialog;
        _ = RefreshAsync();
    }

    [RelayCommand]
    public async Task RefreshAsync()
    {
        var result = await _vpnService.InspectAsync();
        VpnStatusText = result.IsVpnActive ? "Active" : "Not active";
        ProviderText = result.DetectedProvider;
        ProxyStatusText = result.IsProxyConfigured
            ? (result.ProxyServer ?? "Enabled")
            : "Disabled";

        Adapters.Clear();
        foreach (var adapter in result.VpnAdapters)
        {
            Adapters.Add(adapter);
        }
        HasAdapters = Adapters.Count > 0;

        var warp = await _vpnService.GetWarpStatusAsync();
        IsWarpInstalled = warp.IsInstalled;
        IsWarpConnected = warp.IsConnected;
        WarpControlStatusText = warp.StatusText;
        WarpButtonText = warp.IsConnected ? "Disconnect WARP" : "Connect WARP";
    }

    [RelayCommand]
    private async Task ToggleWarpAsync()
    {
        if (!IsWarpInstalled)
        {
            return;
        }

        var targetConnect = !IsWarpConnected;
        var action = new TroubleshootingAction
        {
            Id = targetConnect ? "warp-connect" : "warp-disconnect",
            Title = targetConnect ? "Connect Cloudflare WARP" : "Disconnect Cloudflare WARP",
            Description = targetConnect
                ? "Connects your local Cloudflare WARP client."
                : "Disconnects your local Cloudflare WARP client.",
            WhatItDoes = $"Runs warp-cli {(targetConnect ? "connect" : "disconnect")} on your PC.",
            Kind = TroubleshootingActionKind.AppAction,
            IsReversible = true,
            RequiresConfirmation = true
        };

        var approved = await _consentDialog.ConfirmActionAsync(action);
        if (!approved)
        {
            return;
        }

        WarpControlStatusText = targetConnect ? "Connecting…" : "Disconnecting…";
        var (_, message) = await _vpnService.SetWarpConnectedAsync(targetConnect);
        WarpControlStatusText = message;
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task CheckExitNodeAsync()
    {
        if (IsCheckingExit) return;
        IsCheckingExit = true;
        ExitIpText = "Checking…";
        WarpTraceText = "—";

        try
        {
            var info = await _vpnService.CheckExitNodeAsync();
            if (!string.IsNullOrWhiteSpace(info.ErrorMessage))
            {
                ExitIpText = "Unavailable";
                WarpTraceText = info.ErrorMessage;
            }
            else
            {
                ExitIpText = info.PublicIp ?? "Unknown";
                WarpTraceText = $"Location: {info.CountryCode ?? "?"} • WARP: {info.WarpStatus ?? "off"}";
            }
        }
        finally
        {
            IsCheckingExit = false;
        }
    }

    [RelayCommand]
    private void OpenWindowsVpnSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "ms-settings:network-vpn",
                UseShellExecute = true
            });
        }
        catch
        {
            // Ignore if settings URI cannot be launched
        }
    }
}
