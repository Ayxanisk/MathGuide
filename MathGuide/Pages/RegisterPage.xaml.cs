using MathGuide.Localization;
using MathGuide.Progress;
using MathGuide.Services;

namespace MathGuide.Pages;

public partial class RegisterPage : ContentPage
{
    public RegisterPage() => InitializeComponent();

    private async void OnCloseTapped(object sender, TappedEventArgs e)
        => await Navigation.PopModalAsync();

    private async void OnRegisterTapped(object sender, TappedEventArgs e)
    {
        var name = NameEntry.Text?.Trim();
        var contact = ContactEntry.Text?.Trim();
        var password = PasswordEntry.Text;
        var confirm = ConfirmPasswordEntry.Text;

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(contact) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert(L.T("Account_CheckFields"), L.T("Account_FillAll"), L.T("Common_Ok"));
            return;
        }

        if (password != confirm)
        {
            await DisplayAlert(L.T("Account_CheckFields"), L.T("Account_Mismatch"), L.T("Common_Ok"));
            return;
        }

        try
        {
            await UserSession.RegisterAsync(name, contact, password);
            // What the student did before signing up belongs to the new account.
            await IPlatformApplication.Current!.Services.GetRequiredService<ProgressStore>()
                .ClaimGuestProgressAsync(UserSession.UserId);
        }
        catch (Exception exception)
        {
            await DisplayAlert(L.T("Register_Failed"), exception.Message, L.T("Common_Ok"));
            return;
        }

        // Закрываем и регистрацию, и страницу входа под ней — возвращаемся в приложение.
        // Навигация берётся у Shell: у уже закрытой страницы она больше не работает.
        var navigation = Shell.Current.Navigation;
        await navigation.PopModalAsync();
        await navigation.PopModalAsync();
        await navigation.PushModalAsync(new ProfilePage());
    }

    private async void OnBackToLoginTapped(object sender, TappedEventArgs e)
        => await Navigation.PopModalAsync();
}
