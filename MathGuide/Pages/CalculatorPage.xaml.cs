using MathGuide.ViewModels;

namespace MathGuide.Pages;

public partial class CalculatorPage : ContentPage
{
    public CalculatorPage(CalculatorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;

        // The keyboard would cover the steps.
        viewModel.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(CalculatorViewModel.HasResult) && viewModel.HasResult)
                await QuestionEntry.HideSoftInputAsync(CancellationToken.None);
        };
    }
}
