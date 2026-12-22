namespace MathGuide.Content;

public enum ReviewStatus
{
    /// <summary>Written or generated, but not checked by a teacher.</summary>
    Draft,
    /// <summary>Checked by a named person on a known date.</summary>
    Reviewed,
    /// <summary>Taken from an official publication that is named in <see cref="Verification.Source"/>.</summary>
    Official
}

public sealed record Verification
{
    public ReviewStatus Status { get; init; } = ReviewStatus.Draft;
    public string? ReviewedBy { get; init; }
    public DateOnly? ReviewedOn { get; init; }
    public string? Source { get; init; }

    public bool IsVerified => Status != ReviewStatus.Draft;
}

public enum BlockKind { Text, Formula, Example, Tip }

/// <summary>One paragraph, formula, example or tip. Text may contain $inline$ and $$display$$ LaTeX.</summary>
public sealed record TheoryBlock
{
    public BlockKind Kind { get; init; }
    public LocalizedText Text { get; init; } = LocalizedText.Empty;
}

public sealed record Subtopic
{
    public string Id { get; init; } = "";
    public LocalizedText Title { get; init; } = LocalizedText.Empty;
    public Verification Verification { get; init; } = new();
    public IReadOnlyList<TheoryBlock> Blocks { get; init; } = [];
}

public enum ProblemType
{
    /// <summary>Qapalı: choose one option.</summary>
    Choice,
    /// <summary>Kodlaşdırılan açıq: type a number or a set of numbers.</summary>
    Coded,
    /// <summary>Yazılı açıq: the student writes a full solution and marks it against ours.</summary>
    Written
}

public enum Difficulty { Easy = 1, Medium = 2, Hard = 3 }

public sealed record SolutionStep
{
    public LocalizedText Text { get; init; } = LocalizedText.Empty;
    /// <summary>The formula or theorem used in this step, if any.</summary>
    public LocalizedText? Rule { get; init; }
}

public sealed record Problem
{
    public string Id { get; init; } = "";
    public ProblemType Type { get; init; }
    public Difficulty Difficulty { get; init; } = Difficulty.Easy;
    public string? SubtopicId { get; init; }
    public LocalizedText Prompt { get; init; } = LocalizedText.Empty;
    public IReadOnlyList<LocalizedText> Options { get; init; } = [];
    public int? CorrectOption { get; init; }
    /// <summary>Accepted values of a coded answer, e.g. "3/4" or "2; 3".</summary>
    public IReadOnlyList<string> Answers { get; init; } = [];
    /// <summary>The answer as shown to the student.</summary>
    public LocalizedText Answer { get; init; } = LocalizedText.Empty;
    public IReadOnlyList<LocalizedText> Hints { get; init; } = [];
    public IReadOnlyList<SolutionStep> Steps { get; init; } = [];
    public Verification Verification { get; init; } = new();
}

public sealed record Topic
{
    public string Id { get; init; } = "";
    public string Section { get; init; } = "";
    public LocalizedText Title { get; init; } = LocalizedText.Empty;
    public LocalizedText Summary { get; init; } = LocalizedText.Empty;
    public IReadOnlyList<Subtopic> Subtopics { get; init; } = [];
    public IReadOnlyList<string> Documents { get; init; } = [];
    public IReadOnlyList<Problem> Problems { get; init; } = [];
}

/// <summary>One content/grade-NN.json file.</summary>
public sealed record GradeFile
{
    public int SchemaVersion { get; init; }
    public int Grade { get; init; }
    public IReadOnlyList<Topic> Topics { get; init; } = [];
}

public sealed record Section
{
    public string Id { get; init; } = "";
    public LocalizedText Title { get; init; } = LocalizedText.Empty;
    /// <summary>Brush key in Colors.xaml.</summary>
    public string Gradient { get; init; } = "GradIndigo";
}

/// <summary>A PDF in Resources/Raw.</summary>
public sealed record ReferenceDocument
{
    public string Id { get; init; } = "";
    public LocalizedText Title { get; init; } = LocalizedText.Empty;
    public string File { get; init; } = "";
    public string Language { get; init; } = "az";
}

/// <summary>Number of tasks and marking rules of the mathematics part of an exam.</summary>
public sealed record ExamBlueprint
{
    public string Id { get; init; } = "";
    public LocalizedText Title { get; init; } = LocalizedText.Empty;
    public int MinGrade { get; init; }
    public int MaxGrade { get; init; }
    public int Choice { get; init; }
    public int Coded { get; init; }
    public int Written { get; init; }
    /// <summary>Marks lost for each wrong closed answer (0.25 in the blok exam).</summary>
    public double WrongChoicePenalty { get; init; }
    public double WrittenWeight { get; init; } = 2;
    public int SuggestedMinutes { get; init; }
    public string Source { get; init; } = "";
}

/// <summary>content/index.json: everything that is not specific to a grade.</summary>
public sealed record ContentIndex
{
    public int SchemaVersion { get; init; }
    public IReadOnlyList<Section> Sections { get; init; } = [];
    public IReadOnlyList<string> GradeFiles { get; init; } = [];
    public IReadOnlyList<ReferenceDocument> Documents { get; init; } = [];
    public IReadOnlyList<ExamBlueprint> Exams { get; init; } = [];
}
