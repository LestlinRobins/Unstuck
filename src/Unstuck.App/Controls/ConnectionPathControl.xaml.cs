using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Unstuck.App.ViewModels;

namespace Unstuck.App.Controls;

public sealed partial class ConnectionPathControl : UserControl
{
    public static readonly DependencyProperty NodesProperty =
        DependencyProperty.Register(
            nameof(Nodes),
            typeof(ObservableCollection<ConnectionNodeViewModel>),
            typeof(ConnectionPathControl),
            new PropertyMetadata(null));

    public ObservableCollection<ConnectionNodeViewModel>? Nodes
    {
        get => (ObservableCollection<ConnectionNodeViewModel>?)GetValue(NodesProperty);
        set => SetValue(NodesProperty, value);
    }

    public ConnectionPathControl()
    {
        InitializeComponent();
    }
}
