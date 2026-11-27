using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Unstuck.App.ViewModels;

namespace Unstuck.App.Views;

public sealed partial class DiagnosticsPage : Page
{
    public DiagnosticsViewModel ViewModel { get; }

    public DiagnosticsPage()
    {
        ViewModel = App.Services.GetRequiredService<DiagnosticsViewModel>();
        InitializeComponent();
    }
}
