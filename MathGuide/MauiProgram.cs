using MathGuide.Content;
using MathGuide.Localization;
using MathGuide.Pages;
using MathGuide.Progress;
using MathGuide.Services;
using MathGuide.ViewModels;
using Microsoft.Extensions.Logging;
using Plugin.Maui.OCR;

namespace MathGuide;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        L.SetLanguage(AppSettings.Language);

        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseOcr()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Сервисы
        builder.Services.AddSingleton<IContentSource, PackageContentSource>();
        builder.Services.AddSingleton<ContentService>();
        builder.Services.AddSingleton(_ => new ProgressStore(AppDatabase.Connection));
        builder.Services.AddSingleton<ISolverService, SolverService>();
        builder.Services.AddSingleton<PdfManagerService>();
        // Необязательный ИИ-помощник: builder.Services.AddSingleton<ISolutionAssistant, ...>();

        // Страницы
        AddPage<HomePage, HomeViewModel>();
        AddPage<RulesPage, RulesViewModel>();
        AddPage<RulesListPage, RulesListViewModel>();
        AddPage<TopicPage, TopicViewModel>();
        AddPage<ProblemsPage, ProblemsViewModel>();
        AddPage<ProblemPage, ProblemViewModel>();
        AddPage<QuizSetupPage, QuizSetupViewModel>();
        AddPage<QuizPage, QuizViewModel>();
        AddPage<QuizResultPage, QuizResultViewModel>();
        AddPage<SearchPage, SearchViewModel>();
        AddPage<BookmarksPage, BookmarksViewModel>();
        AddPage<ProgressPage, ProgressViewModel>();
        AddPage<CalculatorPage, CalculatorViewModel>();

        Nav.RegisterRoutes();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();

        void AddPage<TPage, TViewModel>() where TPage : Page where TViewModel : class
        {
            builder.Services.AddTransient<TPage>();
            builder.Services.AddTransient<TViewModel>();
        }
    }
}
