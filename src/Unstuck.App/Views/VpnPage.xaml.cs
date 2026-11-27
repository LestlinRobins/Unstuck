using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Unstuck.App.ViewModels;

namespace Unstuck.App.Views;

public sealed partial class VpnPage : Page
{
    public VpnViewModel ViewModel { get; }

    public VpnPage()
    {
        ViewModel = App.Services.GetRequiredService<VpnViewModel>();
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _ = ViewModel.RefreshAsync();
    }
}
