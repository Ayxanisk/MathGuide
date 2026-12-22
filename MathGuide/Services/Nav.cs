using MathGuide.Content;
using MathGuide.Pages;
using MathGuide.Practice;

namespace MathGuide.Services;

/// <summary>Every navigation in the app, so route names and parameters live in one place.</summary>
public static class Nav
{
    public static void RegisterRoutes()
    {
        Routing.RegisterRoute("topics", typeof(RulesListPage));
        Routing.RegisterRoute("topic", typeof(TopicPage));
        Routing.RegisterRoute("problems", typeof(ProblemsPage));
        Routing.RegisterRoute("problem", typeof(ProblemPage));
        Routing.RegisterRoute("quiz", typeof(QuizPage));
        Routing.RegisterRoute("result", typeof(QuizResultPage));
        Routing.RegisterRoute("search", typeof(SearchPage));
        Routing.RegisterRoute("bookmarks", typeof(BookmarksPage));
    }

    public static Task TopicsAsync(int grade, string sectionId) => GoAsync("topics", ("grade", grade), ("section", sectionId));
    public static Task TopicAsync(string id) => GoAsync("topic", ("id", id));
    public static Task ProblemsAsync(string topicId) => GoAsync("problems", ("id", topicId));
    public static Task ProblemAsync(string id, bool showSolution = false) => GoAsync("problem", ("id", id), ("solution", showSolution));
    public static Task QuizAsync(Quiz quiz) => GoAsync("quiz", ("quiz", quiz));
    /// <summary>Replaces the quiz page, so "back" does not return to a finished quiz.</summary>
    public static Task ResultAsync(QuizSession session) => GoAsync("../result", ("session", session));
    public static Task SearchAsync() => GoAsync("search");
    public static Task BookmarksAsync() => GoAsync("bookmarks");
    public static Task BackAsync() => GoAsync("..");
    public static Task TabAsync(string route) => GoAsync($"//{route}");

    public static Task HitAsync(SearchHit hit) =>
        hit.Kind == SearchHitKind.Topic ? TopicAsync(hit.Id) : ProblemAsync(hit.Id);

    public static Task AccountAsync() => Shell.Current.Navigation.PushModalAsync(
        UserSession.IsAuthenticated ? new ProfilePage() : new LoginPage());

    private static Task GoAsync(string route, params (string Key, object Value)[] parameters)
    {
        var query = new ShellNavigationQueryParameters();
        foreach (var (key, value) in parameters)
            query[key] = value;
        return Shell.Current.GoToAsync(route, query);
    }
}
