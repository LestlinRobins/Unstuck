using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Unstuck.App.ViewModels;

namespace Unstuck.App.Views;

public sealed partial class HomePage : Page
{
    public HomeViewModel ViewModel { get; }

    public HomePage()
    {
        ViewModel = App.Services.GetRequiredService<HomeViewModel>();
        InitializeComponent();
    }
}
