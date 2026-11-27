using Microsoft.UI.Xaml;
using Unstuck.Core.Models;

namespace Unstuck.App.Services;

public interface IThemeService
{
    AppThemePreference CurrentTheme { get; }
    void Initialize(FrameworkElement rootElement);
    void SetTheme(AppThemePreference theme);
}

public sealed class ThemeService : IThemeService
{
    private FrameworkElement? _rootElement;

    public AppThemePreference CurrentTheme { get; private set; } = AppThemePreference.System;

    public void Initialize(FrameworkElement rootElement)
    {
        _rootElement = rootElement;
        ApplyTheme(CurrentTheme);
    }

    public void SetTheme(AppThemePreference theme)
    {
        CurrentTheme = theme;
        ApplyTheme(theme);
    }

    private void ApplyTheme(AppThemePreference theme)
    {
        if (_rootElement is null)
        {
            return;
        }

        _rootElement.RequestedTheme = theme switch
        {
            AppThemePreference.Light => ElementTheme.Light,
            AppThemePreference.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
    }
}
