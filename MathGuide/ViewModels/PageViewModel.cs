using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Localization;

namespace MathGuide.ViewModels;

/// <summary>Loading and error state shared by every page; shown by StateView.</summary>
public abstract partial class PageViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasState))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError), nameof(HasState))]
    private string? _error;

    public bool HasError => Error is not null;
    public bool HasState => IsBusy || HasError;

    protected abstract Task OnLoadAsync();

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy)
            return;
        Error = null;
        IsBusy = true;
        try
        {
            await OnLoadAsync();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            Error = L.T("Common_LoadError");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
