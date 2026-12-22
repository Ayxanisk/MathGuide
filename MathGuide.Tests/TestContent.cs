using MathGuide.Content;

namespace MathGuide.Tests;

/// <summary>The content that ships in the app, plus small made-up problems.</summary>
internal static class TestContent
{
    public static readonly string RawFolder = Path.Combine(AppContext.BaseDirectory, "Raw");

    private static readonly Lazy<Task<ContentLibrary>> Shipped =
        new(() => ContentLoader.LoadAsync(new FolderContentSource(RawFolder)));

    public static Task<ContentLibrary> LoadAsync() => Shipped.Value;

    public static Problem Choice(string id, int correct = 0, Verification? verification = null) => new()
    {
        Id = id, Type = ProblemType.Choice, Prompt = new("?"), Answer = new("1"), CorrectOption = correct,
        Options = [new("1"), new("2"), new("3")], Hints = [new("h")], Steps = [new() { Text = new("s") }],
        Verification = verification ?? new()
    };

    public static Problem Coded(string id, params string[] answers) => new()
    {
        Id = id, Type = ProblemType.Coded, Prompt = new("?"), Answer = new(answers[0]), Answers = answers,
        Hints = [new("h")], Steps = [new() { Text = new("s") }]
    };

    public static Problem Written(string id) => new()
    {
        Id = id, Type = ProblemType.Written, Prompt = new("?"), Answer = new("1"),
        Hints = [new("h")], Steps = [new() { Text = new("s") }]
    };

    public static ProblemEntry Entry(Problem problem, string topicId = "t", int grade = 5) =>
        new(grade, new Topic { Id = topicId, Section = "algebra", Title = new("T"), Summary = new("S") }, problem);

    public static ContentLibrary Library(params (string Topic, int Grade, Problem[] Problems)[] topics) => new(
        new ContentIndex { SchemaVersion = 1, Sections = [new() { Id = "algebra", Title = new("Cəbr") }] },
        topics.GroupBy(topic => topic.Grade).Select(group => new GradeFile
        {
            SchemaVersion = 1, Grade = group.Key,
            Topics = group.Select(topic => new Topic
            {
                Id = topic.Topic, Section = "algebra", Title = new(topic.Topic), Summary = new("S"), Problems = topic.Problems,
                Subtopics = [new() { Id = topic.Topic + "-1", Title = new("x"), Blocks = [new() { Text = new("x") }] }]
            }).ToList()
        }).ToList());
}
