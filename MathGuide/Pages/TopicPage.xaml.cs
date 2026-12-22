using MathGuide.ViewModels;

namespace MathGuide.Pages;

public partial class TopicPage : ContentPage
{
    private readonly TopicViewModel _viewModel;

    public TopicPage(TopicViewModel viewModel)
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
