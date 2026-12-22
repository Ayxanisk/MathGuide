using System.ComponentModel;
using MathGuide.ViewModels;

namespace MathGuide.Pages;

public partial class ProblemPage : ContentPage
{
    private readonly ProblemViewModel _viewModel;

    public ProblemPage(ProblemViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        AnswerInput.ResponseChanged += (_, response) => _viewModel.Response = response;
        AnswerInput.Submitted += (_, _) => _viewModel.CheckCommand.Execute(null);
        _viewModel.PropertyChanged += OnViewModelChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.Problem is null)
            await _viewModel.LoadAsync();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProblemViewModel.Problem) && _viewModel.Problem is { } problem)
            AnswerInput.Show(problem, _viewModel.Response, enabled: !_viewModel.SolutionShown);
    }
}
