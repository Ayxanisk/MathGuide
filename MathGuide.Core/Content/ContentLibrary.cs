namespace MathGuide.Content;

/// <summary>A topic together with the grade it belongs to.</summary>
public sealed record TopicEntry(int Grade, Topic Topic);

/// <summary>A problem together with its grade and topic.</summary>
public sealed record ProblemEntry(int Grade, Topic Topic, Problem Problem);

public sealed record ProblemFilter
{
    public int? Grade { get; init; }
    public string? SectionId { get; init; }
    public string? TopicId { get; init; }
    public Difficulty? Difficulty { get; init; }
    public ProblemType? Type { get; init; }
    public bool VerifiedOnly { get; init; }
}

/// <summary>All loaded content, with the lookups the screens need.</summary>
public sealed class ContentLibrary
{
    private readonly Dictionary<string, TopicEntry> _topics = [];
    private readonly Dictionary<string, ProblemEntry> _problems = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Section> _sections;
    private readonly Dictionary<string, ReferenceDocument> _documents;

    public ContentLibrary(ContentIndex index, IReadOnlyList<GradeFile> grades)
    {
        Index = index;
        Grades = grades.OrderBy(file => file.Grade).ToList();
        _sections = index.Sections.ToDictionary(section => section.Id);
        _documents = index.Documents.ToDictionary(document => document.Id);

        foreach (var file in Grades)
        foreach (var topic in file.Topics)
        {
            if (!_topics.TryAdd(topic.Id, new TopicEntry(file.Grade, topic)))
                throw new ContentException($"Duplicate topic id '{topic.Id}'.");
            foreach (var problem in topic.Problems)
                if (!_problems.TryAdd(problem.Id, new ProblemEntry(file.Grade, topic, problem)))
                    throw new ContentException($"Duplicate problem id '{problem.Id}'.");
        }
    }

    public ContentIndex Index { get; }
    public IReadOnlyList<GradeFile> Grades { get; }
    public IReadOnlyCollection<TopicEntry> AllTopics => _topics.Values;
    public IReadOnlyCollection<ProblemEntry> AllProblems => _problems.Values;

    public TopicEntry? FindTopic(string? id) => id is null ? null : _topics.GetValueOrDefault(id);
    public ProblemEntry? FindProblem(string? id) => id is null ? null : _problems.GetValueOrDefault(id.Trim());
    public Section? FindSection(string id) => _sections.GetValueOrDefault(id);
    public ReferenceDocument? FindDocument(string id) => _documents.GetValueOrDefault(id);
    public ExamBlueprint? FindExam(string? id) => Index.Exams.FirstOrDefault(exam => exam.Id == id);

    public IReadOnlyList<TopicEntry> GetTopics(int grade, string? sectionId = null) =>
        _topics.Values
            .Where(entry => entry.Grade == grade && (sectionId is null || entry.Topic.Section == sectionId))
            .ToList();

    public IReadOnlyList<ProblemEntry> GetProblems(ProblemFilter filter) =>
        _problems.Values.Where(entry =>
                (filter.Grade is null || entry.Grade == filter.Grade) &&
                (filter.SectionId is null || entry.Topic.Section == filter.SectionId) &&
                (filter.TopicId is null || entry.Topic.Id == filter.TopicId) &&
                (filter.Difficulty is null || entry.Problem.Difficulty == filter.Difficulty) &&
                (filter.Type is null || entry.Problem.Type == filter.Type) &&
                (!filter.VerifiedOnly || entry.Problem.Verification.IsVerified))
            .ToList();
}
