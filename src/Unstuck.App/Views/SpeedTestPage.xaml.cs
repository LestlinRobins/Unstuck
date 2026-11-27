using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Unstuck.App.ViewModels;

namespace Unstuck.App.Views;

public sealed partial class SpeedTestPage : Page
{
    public SpeedTestViewModel ViewModel { get; }

    public SpeedTestPage()
    {
        ViewModel = App.Services.GetRequiredService<SpeedTestViewModel>();
        InitializeComponent();
    }
}
