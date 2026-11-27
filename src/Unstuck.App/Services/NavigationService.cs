using Microsoft.UI.Xaml.Controls;

namespace Unstuck.App.Services;

public interface INavigationService
{
    event EventHandler<string>? Navigated;
    void Initialize(Frame frame);
    bool NavigateTo(string pageKey, object? parameter = null);
    string CurrentPageKey { get; }
}

public sealed class NavigationService : INavigationService
{
    private Frame? _frame;
    private readonly Dictionary<string, Type> _pages = new();

    public event EventHandler<string>? Navigated;
    public string CurrentPageKey { get; private set; } = "Home";

    public void Register(string key, Type pageType) => _pages[key] = pageType;

    public void Initialize(Frame frame)
    {
        _frame = frame;
    }

    public bool NavigateTo(string pageKey, object? parameter = null)
    {
        if (_frame is null || !_pages.TryGetValue(pageKey, out var pageType))
        {
            return false;
        }

        if (_frame.CurrentSourcePageType == pageType && parameter is null)
        {
            return false;
        }

        CurrentPageKey = pageKey;
        var result = _frame.Navigate(pageType, parameter);
        if (result)
        {
            Navigated?.Invoke(this, pageKey);
        }

        return result;
    }
}
