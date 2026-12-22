using MathGuide.Services;

namespace MathGuide.Controls;

public partial class HeaderView : ContentView
{
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(HeaderView), string.Empty,
        propertyChanged: (view, _, value) => ((HeaderView)view).TitleLabel.Text = (string)value);

    public HeaderView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            UserSession.Changed += OnUserChanged;
            ShowAvatar();
        };
        Unloaded += (_, _) => UserSession.Changed -= OnUserChanged;
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    private void OnUserChanged(object? sender, EventArgs e) => Dispatcher.Dispatch(ShowAvatar);
    private void ShowAvatar() => Avatar.Source = UserSession.AvatarPath;

    private async void OnSearch(object? sender, EventArgs e) => await Nav.SearchAsync();
    private async void OnBookmarks(object? sender, EventArgs e) => await Nav.BookmarksAsync();
    private async void OnAccount(object? sender, EventArgs e) => await Nav.AccountAsync();
}
