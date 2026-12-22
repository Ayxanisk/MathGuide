using MathGuide.ViewModels;

namespace MathGuide.Pages;

public partial class ProblemsPage : ContentPage
{
    private readonly ProblemsViewModel _viewModel;

    public ProblemsPage(ProblemsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
