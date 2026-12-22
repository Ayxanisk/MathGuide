using SQLite;

namespace MathGuide.Progress;

// Row keys start with the user id, so two accounts on one phone can import the same backup.

public sealed class QuizAttempt
{
    [PrimaryKey] public string Key { get; set; } = "";
    [Indexed] public int UserId { get; set; }
    public string Id { get; set; } = "";
    public string Mode { get; set; } = "";
    public int? Grade { get; set; }
    public string? TopicId { get; set; }
    public string? ExamId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime FinishedAtUtc { get; set; }
    public int QuestionCount { get; set; }
    public int CorrectCount { get; set; }
    /// <summary>0…100.</summary>
    public double Score { get; set; }
}

public sealed class AnswerRecord
{
    [PrimaryKey] public string Key { get; set; } = "";
    [Indexed] public int UserId { get; set; }
    public string Id { get; set; } = "";
    /// <summary>Null when the problem was solved on its own, outside a quiz.</summary>
    [Indexed] public string? AttemptId { get; set; }
    public string ProblemId { get; set; } = "";
    public string TopicId { get; set; } = "";
    public int Grade { get; set; }
    public int Difficulty { get; set; }
    /// <summary>0…1; written tasks can earn part of a mark.</summary>
    public double Credit { get; set; }
    public string Response { get; set; } = "";
    public DateTime AnsweredAtUtc { get; set; }
}

public enum BookmarkKind { Topic, Problem }

public sealed class Bookmark
{
    [PrimaryKey] public string Key { get; set; } = "";
    [Indexed] public int UserId { get; set; }
    public BookmarkKind Kind { get; set; }
    public string TargetId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class TopicVisit
{
    [PrimaryKey] public string Key { get; set; } = "";
    [Indexed] public int UserId { get; set; }
    public string TopicId { get; set; } = "";
    public DateTime LastOpenedAtUtc { get; set; }
}
