using MathGuide.Content;

namespace MathGuide.Practice;

public enum QuizMode { Practice, Exam }

public sealed record Quiz
{
    public QuizMode Mode { get; init; }
    public int? Grade { get; init; }
    public string? TopicId { get; init; }
    public ExamBlueprint? Exam { get; init; }
    public IReadOnlyList<ProblemEntry> Questions { get; init; } = [];
    /// <summary>How many tasks the bank could not supply for a full exam.</summary>
    public int Missing { get; init; }
    public int Drafts => Questions.Count(entry => !entry.Problem.Verification.IsVerified);
}

public sealed class QuizBuilder(ContentLibrary library, Random? random = null)
{
    private readonly Random _random = random ?? Random.Shared;

    public Quiz BuildPractice(ProblemFilter filter, int count) => new()
    {
        Mode = QuizMode.Practice,
        Grade = filter.Grade,
        TopicId = filter.TopicId,
        Questions = Pick(library.GetProblems(filter), count)
    };

    /// <summary>Builds a mixed set with the exam's number of closed, coded and written tasks.</summary>
    public Quiz BuildExam(ExamBlueprint exam, bool verifiedOnly = false)
    {
        var pool = library.GetProblems(new ProblemFilter { VerifiedOnly = verifiedOnly })
            .Where(entry => entry.Grade >= exam.MinGrade && entry.Grade <= exam.MaxGrade).ToList();

        var questions = new List<ProblemEntry>();
        foreach (var (type, count) in new[]
                 {
                     (ProblemType.Choice, exam.Choice), (ProblemType.Coded, exam.Coded), (ProblemType.Written, exam.Written)
                 })
            questions.AddRange(Pick(pool.Where(entry => entry.Problem.Type == type), count));

        return new Quiz
        {
            Mode = QuizMode.Exam,
            Exam = exam,
            Questions = questions,
            Missing = exam.Choice + exam.Coded + exam.Written - questions.Count
        };
    }

    /// <summary>Random problems, taken from as many different topics as possible.</summary>
    private List<ProblemEntry> Pick(IEnumerable<ProblemEntry> pool, int count)
    {
        var shuffled = pool.ToArray();
        _random.Shuffle(shuffled);
        var seen = new Dictionary<string, int>();
        return shuffled
            .Select(entry =>
            {
                var round = seen.GetValueOrDefault(entry.Topic.Id);
                seen[entry.Topic.Id] = round + 1;
                return (entry, round);
            })
            .OrderBy(item => item.round)
            .Take(Math.Max(count, 0))
            .Select(item => item.entry)
            .ToList();
    }
}
