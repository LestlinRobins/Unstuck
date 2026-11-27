using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Unstuck.App.ViewModels;

namespace Unstuck.App.Views;

public sealed partial class ConnectionDetailsPage : Page
{
    public ConnectionDetailsViewModel ViewModel { get; }

    public ConnectionDetailsPage()
    {
        ViewModel = App.Services.GetRequiredService<ConnectionDetailsViewModel>();
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.RefreshFromState();
    }
}
