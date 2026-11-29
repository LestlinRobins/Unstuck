using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Unstuck.App.Services;
using Unstuck.App.ViewModels;
using Windows.Graphics;

namespace Unstuck.App;

public sealed partial class MainWindow : Window
{
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;
    private readonly IConsentDialogService _consentDialogService;
    private readonly IReportExportService _reportExportService;

    public MainWindow(
        INavigationService navigationService,
        IThemeService themeService,
        IConsentDialogService consentDialogService,
        IReportExportService reportExportService,
        SharedAppState state)
    {
        _navigationService = navigationService;
        _themeService = themeService;
        _consentDialogService = consentDialogService;
        _reportExportService = reportExportService;

        InitializeComponent();

        SystemBackdrop = new MicaBackdrop { Kind = MicaKind.Base };
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        ConfigureWindowSize();

        _themeService.Initialize(RootGrid);
        _themeService.SetTheme(state.Settings.Theme);
        _consentDialogService.Initialize(RootGrid);
        _reportExportService.Initialize(RootGrid, this);
        _navigationService.Initialize(ContentFrame);
        _navigationService.Navigated += OnNavigated;

        NavView.SelectedItem = NavView.MenuItems[0];
        _navigationService.NavigateTo("Home");
    }

    private void ConfigureWindowSize()
    {
        AppWindow.Resize(new SizeInt32(1060, 740));
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            AppWindow.SetIcon(iconPath);
        }

        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = 760;
            presenter.PreferredMinimumHeight = 560;
        }
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.IsSettingsSelected)
        {
            _navigationService.NavigateTo("Settings");
            return;
        }

        if (args.SelectedItemContainer?.Tag is string tag)
        {
            _navigationService.NavigateTo(tag);
        }
    }

    private void OnNavigated(object? sender, string pageKey)
    {
        if (pageKey == "Settings")
        {
            NavView.SelectedItem = NavView.SettingsItem;
            return;
        }

        foreach (var item in NavView.MenuItems.OfType<NavigationViewItem>())
        {
            if (item.Tag as string == pageKey)
            {
                NavView.SelectedItem = item;
                break;
            }
        }
    }
}
