namespace MathGuide.Controls;

/// <summary>
/// Shows HTML from <see cref="MathGuide.Rendering.MathHtml"/>. Give it a "*" row: it scrolls by itself.
/// </summary>
public sealed class MathView : ContentView
{
    public static readonly BindableProperty HtmlProperty = BindableProperty.Create(
        nameof(Html), typeof(string), typeof(MathView), null,
        propertyChanged: (view, _, value) => ((MathView)view).Show((string?)value));

    private readonly WebView _web = new() { BackgroundColor = Colors.Transparent };

    public MathView()
    {
        // Content is local. Anything that tries to leave the page is blocked.
        _web.Navigating += (_, e) => e.Cancel = e.Url.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                                                && !e.Url.StartsWith("https://appdir", StringComparison.OrdinalIgnoreCase);
        Content = _web;
    }

    public string? Html
    {
        get => (string?)GetValue(HtmlProperty);
        set => SetValue(HtmlProperty, value);
    }

    // No BaseUrl: MAUI then resolves "katex/..." inside the app package on every platform.
    private void Show(string? html) =>
        _web.Source = new HtmlWebViewSource { Html = html ?? string.Empty };
}
