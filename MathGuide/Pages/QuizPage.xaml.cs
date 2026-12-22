using System.ComponentModel;
using MathGuide.Localization;
using MathGuide.Services;
using MathGuide.ViewModels;

namespace MathGuide.Pages;

public partial class QuizPage : ContentPage
{
    private readonly QuizViewModel _viewModel;
    private readonly IDispatcherTimer _timer;

    public QuizPage(QuizViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        BackBehavior.Command = new Command(async () => await LeaveAsync());

        AnswerInput.ResponseChanged += (_, response) => _viewModel.Answer(response);
        AnswerInput.Submitted += (_, _) => _viewModel.NextCommand.Execute(null);
        _viewModel.PropertyChanged += OnViewModelChanged;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += async (_, _) => await _viewModel.TickAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ShowInput();
        _timer.Start();
        await _viewModel.TickAsync();
    }

    protected override void OnDisappearing()
    {
        _timer.Stop();
        base.OnDisappearing();
    }

    protected override bool OnBackButtonPressed()
    {
        Dispatcher.Dispatch(async () => await LeaveAsync());
        return true;
    }

    private async Task LeaveAsync()
    {
        if (await DisplayAlert(L.T("Quiz_Leave"), L.T("Quiz_LeaveText"), L.T("Quiz_Leave"), L.T("Common_Cancel")))
            await Nav.BackAsync();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(QuizViewModel.Question))
            ShowInput();
    }

    private void ShowInput()
    {
        if (_viewModel.Question is { } question)
            AnswerInput.Show(question.Problem, question.Response, enabled: !question.IsChecked && !_viewModel.IsClosed);
    }
}
