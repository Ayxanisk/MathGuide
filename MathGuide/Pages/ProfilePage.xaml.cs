using MathGuide.Localization;
using MathGuide.Services;

namespace MathGuide.Pages;

public partial class ProfilePage : ContentPage
{
    public ProfilePage()
    {
        InitializeComponent();
        NameEntry.Text = UserSession.Name;
        EmailEntry.Text = UserSession.Email;
        AvatarImage.Source = UserSession.AvatarPath;
    }

    private async void OnCloseTapped(object sender, TappedEventArgs e) =>
        await Navigation.PopModalAsync();

    private async void OnChangeAvatarTapped(object sender, TappedEventArgs e)
    {
        try
        {
            if (await MediaPicker.Default.PickPhotoAsync() is not { } photo)
                return;

            // A new name every time: image controls cache by path. The id keeps accounts apart.
            var previous = UserSession.AvatarPath;
            var targetPath = Path.Combine(FileSystem.Current.AppDataDirectory,
                $"avatar-{UserSession.UserId}-{DateTime.UtcNow.Ticks}{Path.GetExtension(photo.FileName)}");
            await using (var source = await photo.OpenReadAsync())
            await using (var target = File.Create(targetPath))
                await source.CopyToAsync(target);

            await UserSession.SetAvatarPathAsync(targetPath);
            AvatarImage.Source = targetPath;
            if (Path.GetFileName(previous).StartsWith($"avatar-{UserSession.UserId}-", StringComparison.Ordinal))
                File.Delete(previous);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            await DisplayAlert(L.T("Common_Failed"), L.T("Profile_PhotoFailed"), L.T("Common_Ok"));
        }
    }

    private async void OnSaveProfileTapped(object sender, TappedEventArgs e)
    {
        var name = NameEntry.Text?.Trim();
        var email = EmailEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
        {
            await DisplayAlert(L.T("Account_CheckFields"), L.T("Account_FillName"), L.T("Common_Ok"));
            return;
        }

        try
        {
            await UserSession.UpdateProfileAsync(name, email);
        }
        catch (Exception exception)
        {
            await DisplayAlert(L.T("Common_Failed"), exception.Message, L.T("Common_Ok"));
            return;
        }
        await DisplayAlert(L.T("Profile_Saved"), L.T("Profile_SavedText"), L.T("Common_Ok"));
    }

    private async void OnChangePasswordTapped(object sender, TappedEventArgs e)
    {
        var password = PasswordEntry.Text;
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
        {
            await DisplayAlert(L.T("Account_CheckFields"), L.T("Account_ShortPassword"), L.T("Common_Ok"));
            return;
        }

        if (password != ConfirmPasswordEntry.Text)
        {
            await DisplayAlert(L.T("Account_CheckFields"), L.T("Account_Mismatch"), L.T("Common_Ok"));
            return;
        }

        try
        {
            await UserSession.SetPasswordAsync(password);
        }
        catch (Exception exception)
        {
            await DisplayAlert(L.T("Common_Failed"), exception.Message, L.T("Common_Ok"));
            return;
        }
        PasswordEntry.Text = string.Empty;
        ConfirmPasswordEntry.Text = string.Empty;
        await DisplayAlert(L.T("Profile_Saved"), L.T("Profile_PasswordChanged"), L.T("Common_Ok"));
    }

    private async void OnLogoutTapped(object sender, TappedEventArgs e)
    {
        UserSession.SignOut();
        await Navigation.PopModalAsync();
    }
}
