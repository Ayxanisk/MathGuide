using MathGuide.ViewModels;

namespace MathGuide.Pages;

public partial class QuizSetupPage : ContentPage
{
    private readonly QuizSetupViewModel _viewModel;

    public QuizSetupPage(QuizSetupViewModel viewModel)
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
