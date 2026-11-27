using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Unstuck.Core.Models;

namespace Unstuck.App.Services;

public interface IConsentDialogService
{
    void Initialize(FrameworkElement rootElement);
    Task<bool> ConfirmActionAsync(TroubleshootingAction action);
}

public sealed class ConsentDialogService : IConsentDialogService
{
    private FrameworkElement? _rootElement;

    public void Initialize(FrameworkElement rootElement)
    {
        _rootElement = rootElement;
    }

    public async Task<bool> ConfirmActionAsync(TroubleshootingAction action)
    {
        if (!action.RequiresConfirmation)
        {
            return true;
        }

        if (_rootElement?.XamlRoot is null)
        {
            return false;
        }

        var kindLabel = action.Kind switch
        {
            TroubleshootingActionKind.AdminRequired => "Requires administrator permission",
            TroubleshootingActionKind.AppAction => "Local network action (reversible)",
            _ => "Guided step"
        };

        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(new TextBlock
        {
            Text = action.Description,
            TextWrapping = TextWrapping.Wrap
        });
        panel.Children.Add(new TextBlock
        {
            Text = "What this does:",
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
        });
        panel.Children.Add(new TextBlock
        {
            Text = action.WhatItDoes,
            TextWrapping = TextWrapping.Wrap
        });
        panel.Children.Add(new TextBlock
        {
            Text = kindLabel,
            FontSize = 12,
            Opacity = 0.75
        });

        var dialog = new ContentDialog
        {
            Title = action.Title,
            Content = panel,
            PrimaryButtonText = "Run action",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = _rootElement.XamlRoot
        };

        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary;
    }
}
