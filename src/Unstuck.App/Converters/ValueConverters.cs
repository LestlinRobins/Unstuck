using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Unstuck.Core.Models;
using Windows.UI;

namespace Unstuck.App.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var flag = value is bool b && b;
        if (Invert)
        {
            flag = !flag;
        }

        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => value is Visibility v && (Invert ? v != Visibility.Visible : v == Visibility.Visible);
}

public sealed class NullOrEmptyToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var hasValue = value is string s ? !string.IsNullOrWhiteSpace(s) : value is not null;
        if (Invert)
        {
            hasValue = !hasValue;
        }

        return hasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}

public sealed class DiagnosticStatusToGlyphConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return value is DiagnosticStatus status ? status switch
        {
            DiagnosticStatus.Passed => "\uE73E",       // CheckMark
            DiagnosticStatus.Failed => "\uE711",       // Cancel / Error X
            DiagnosticStatus.Warning => "\uE7BA",      // Warning
            DiagnosticStatus.Running => "\uE895",      // Sync
            DiagnosticStatus.Skipped => "\uE738",      // Remove / Dash
            _ => "\uE9CE"                              // Unknown / Help
        } : "\uE9CE";
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}

public sealed class DiagnosticStatusToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Healthy = new(Color.FromArgb(255, 16, 124, 16));
    private static readonly SolidColorBrush Warning = new(Color.FromArgb(255, 157, 93, 0));
    private static readonly SolidColorBrush Failed = new(Color.FromArgb(255, 196, 43, 28));
    private static readonly SolidColorBrush Running = new(Color.FromArgb(255, 0, 103, 192));
    private static readonly SolidColorBrush Neutral = new(Color.FromArgb(255, 118, 118, 118));

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return value is DiagnosticStatus status ? status switch
        {
            DiagnosticStatus.Passed => Healthy,
            DiagnosticStatus.Warning => Warning,
            DiagnosticStatus.Failed => Failed,
            DiagnosticStatus.Running => Running,
            _ => Neutral
        } : Neutral;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
