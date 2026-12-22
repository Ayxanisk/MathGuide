using MathGuide.ViewModels;

namespace MathGuide.Pages;

public partial class QuizResultPage : ContentPage
{
    public QuizResultPage(QuizResultViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
