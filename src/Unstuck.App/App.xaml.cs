using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Unstuck.App.Services;
using Unstuck.App.ViewModels;
using Unstuck.App.Views;
using Unstuck.Core.Diagnosis;
using Unstuck.Core.Engine;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Mocks;
using Unstuck.Core.Reporting;
using Unstuck.Core.Storage;
using Unstuck.Platform.Windows.Probes;
using Unstuck.Platform.Windows.Troubleshooting;

namespace Unstuck.App;

public partial class App : Application
{
    private Window? _window;

    public static IServiceProvider Services { get; private set; } = null!;

    public App()
    {
        InitializeComponent();
        Services = ConfigureServices();
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        // Phase 2: Real Windows Connectivity Diagnostic Engine
        services.AddSingleton<IAdapterProbe, WindowsAdapterProbe>();
        services.AddSingleton<IGatewayProbe, WindowsGatewayProbe>();
        services.AddSingleton<IDnsProbe, WindowsDnsProbe>();
        services.AddSingleton<IInternetProbe, WindowsInternetProbe>();
        services.AddSingleton<IHttpsProbe, WindowsHttpsProbe>();
        services.AddSingleton<IStabilityProbe, WindowsStabilityProbe>();
        services.AddSingleton<IRouteProbe, WindowsRouteProbe>();
        services.AddSingleton<IDiagnosisInterpreter, RulesBasedDiagnosisInterpreter>();
        services.AddSingleton<IDiagnosticEngine, ConnectivityDiagnosticEngine>();
        services.AddSingleton<ITroubleshootingService, WindowsTroubleshootingService>();
        services.AddSingleton<ISpeedTestService, WindowsSpeedTestService>();
        services.AddSingleton<IVpnInspectionService, WindowsVpnInspectionService>();

        services.AddSingleton<IHistoryService, JsonHistoryService>();
        services.AddSingleton<ISettingsService, JsonSettingsService>();
        services.AddSingleton<DiagnosticReportGenerator>();
        services.AddSingleton<SharedAppState>();

        // App Services
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IConsentDialogService, ConsentDialogService>();
        services.AddSingleton<IReportExportService, ReportExportService>();
        services.AddSingleton<NavigationService>(sp =>
        {
            var nav = new NavigationService();
            nav.Register("Home", typeof(HomePage));
            nav.Register("Diagnostics", typeof(DiagnosticsPage));
            nav.Register("Details", typeof(ConnectionDetailsPage));
            nav.Register("SpeedTest", typeof(SpeedTestPage));
            nav.Register("Vpn", typeof(VpnPage));
            nav.Register("History", typeof(HistoryPage));
            nav.Register("Settings", typeof(SettingsPage));
            return nav;
        });
        services.AddSingleton<INavigationService>(sp => sp.GetRequiredService<NavigationService>());

        // ViewModels
        services.AddSingleton<HomeViewModel>();
        services.AddSingleton<DiagnosticsViewModel>();
        services.AddSingleton<ConnectionDetailsViewModel>();
        services.AddSingleton<SpeedTestViewModel>();
        services.AddSingleton<VpnViewModel>();
        services.AddSingleton<HistoryViewModel>();
        services.AddSingleton<SettingsViewModel>();

        // Window
        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = Services.GetRequiredService<MainWindow>();
        _window.Activate();
    }
}
