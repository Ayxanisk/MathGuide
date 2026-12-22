using MathGuide.Localization;
using MathGuide.Services;

namespace MathGuide.Pages;

public partial class LoginPage : ContentPage
{
    public LoginPage() => InitializeComponent();

    private async void OnCloseTapped(object sender, TappedEventArgs e)
        => await Navigation.PopModalAsync();

    private async void OnLoginTapped(object sender, TappedEventArgs e)
    {
        var login = LoginEntry.Text?.Trim();
        var password = PasswordEntry.Text;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert(L.T("Account_CheckFields"), L.T("Account_FillLogin"), L.T("Common_Ok"));
            return;
        }

        try
        {
            await UserSession.SignInAsync(login, password);
        }
        catch (Exception exception)
        {
            await DisplayAlert(L.T("Login_Failed"), exception.Message, L.T("Common_Ok"));
            return;
        }

        // Навигация берётся у Shell: у уже закрытой страницы она больше не работает.
        var navigation = Shell.Current.Navigation;
        await navigation.PopModalAsync();
        await navigation.PushModalAsync(new ProfilePage());
    }

    private async void OnGuestTapped(object sender, TappedEventArgs e)
        => await Navigation.PopModalAsync();

    private async void OnForgotPasswordTapped(object sender, TappedEventArgs e)
        => await DisplayAlert(L.T("Login_Forgot"), L.T("Login_ForgotText"), L.T("Common_Ok"));

    private async void OnGoToRegisterTapped(object sender, TappedEventArgs e)
        => await Navigation.PushModalAsync(new RegisterPage());
}
