using MathGuide.ViewModels;

namespace MathGuide.Pages;

public partial class RulesListPage : ContentPage
{
    private readonly RulesListViewModel _viewModel;

    public RulesListPage(RulesListViewModel viewModel)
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
