using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Unstuck.Core.Interfaces;

namespace Unstuck.App.ViewModels;

public sealed partial class VpnViewModel : ObservableObject
{
    private readonly IVpnInspectionService _vpnService;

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

    public VpnViewModel(IVpnInspectionService vpnService)
    {
        _vpnService = vpnService;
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
