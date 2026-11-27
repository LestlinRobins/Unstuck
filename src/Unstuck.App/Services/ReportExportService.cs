using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Unstuck.Core.Models;
using Unstuck.Core.Reporting;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Unstuck.App.Services;

public interface IReportExportService
{
    void Initialize(FrameworkElement rootElement, Window window);
    Task<string?> ShowExportDialogAsync(DiagnosticSession session);
}

public sealed class ReportExportService : IReportExportService
{
    private readonly DiagnosticReportGenerator _generator;
    private FrameworkElement? _rootElement;
    private Window? _window;

    public ReportExportService(DiagnosticReportGenerator generator)
    {
        _generator = generator;
    }

    public void Initialize(FrameworkElement rootElement, Window window)
    {
        _rootElement = rootElement;
        _window = window;
    }

    public async Task<string?> ShowExportDialogAsync(DiagnosticSession session)
    {
        if (_rootElement?.XamlRoot is null || _window is null)
        {
            return null;
        }

        var redactToggle = new ToggleSwitch
        {
            Header = "Redact sensitive information (recommended)",
            OnContent = "IPs, SSID, and adapter name masked",
            OffContent = "Full unredacted details included",
            IsOn = true
        };

        var previewBox = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            MaxHeight = 240,
            Text = _generator.FormatMarkdown(session, redactSensitiveInfo: true)
        };

        redactToggle.Toggled += (_, _) =>
        {
            previewBox.Text = _generator.FormatMarkdown(session, redactToggle.IsOn);
        };

        var panel = new StackPanel { Spacing = 10, MinWidth = 460 };
        panel.Children.Add(new TextBlock
        {
            Text = "Before sharing, note that diagnostic reports may contain IP addresses, Wi-Fi network names (SSIDs), and adapter details.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = 0.85
        });
        panel.Children.Add(redactToggle);
        panel.Children.Add(previewBox);

        var dialog = new ContentDialog
        {
            Title = "Export diagnostic report",
            Content = panel,
            PrimaryButtonText = "Copy to clipboard",
            SecondaryButtonText = "Save file...",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = _rootElement.XamlRoot
        };

        var result = await dialog.ShowAsync();
        var content = _generator.FormatMarkdown(session, redactToggle.IsOn);

        if (result == ContentDialogResult.Primary)
        {
            var package = new DataPackage();
            package.SetText(content);
            Clipboard.SetContent(package);
            return "Diagnostic report copied to clipboard.";
        }

        if (result == ContentDialogResult.Secondary)
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = $"unstuck-report-{session.StartedAt:yyyyMMdd-HHmm}"
            };
            picker.FileTypeChoices.Add("Markdown Report", [".md"]);
            picker.FileTypeChoices.Add("Text File", [".txt"]);

            var hwnd = WindowNative.GetWindowHandle(_window);
            InitializeWithWindow.Initialize(picker, hwnd);

            var file = await picker.PickSaveFileAsync();
            if (file is not null)
            {
                await File.WriteAllTextAsync(file.Path, content);
                return $"Saved report to {file.Name}.";
            }
        }

        return null;
    }
}
