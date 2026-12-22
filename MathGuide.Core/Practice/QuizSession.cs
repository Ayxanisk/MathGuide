using MathGuide.Content;

namespace MathGuide.Practice;

public sealed class QuestionState(ProblemEntry entry)
{
    public ProblemEntry Entry { get; } = entry;
    public Problem Problem => Entry.Problem;
    public string? Response { get; internal set; }
    /// <summary>0…1. Null until a written answer has been marked.</summary>
    public double? Credit { get; internal set; }
    /// <summary>In practice mode the answer cannot be changed after it has been checked.</summary>
    public bool IsChecked { get; internal set; }

    public bool IsAnswered => !string.IsNullOrWhiteSpace(Response);
    public bool NeedsMark => Problem.Type == ProblemType.Written && IsAnswered && Credit is null;
}

public sealed record QuizScore(double Score, int Correct, int Wrong, int Skipped, double Credit, int Total)
{
    public double Accuracy => Total == 0 ? 0 : Credit / Total;
}

/// <summary>One run through a quiz: holds answers and computes the score.</summary>
public sealed class QuizSession
{
    public QuizSession(Quiz quiz, DateTime startedAtUtc)
    {
        Quiz = quiz;
        StartedAtUtc = startedAtUtc;
        Questions = quiz.Questions.Select(entry => new QuestionState(entry)).ToList();
    }

    public Quiz Quiz { get; }
    public DateTime StartedAtUtc { get; }
    public IReadOnlyList<QuestionState> Questions { get; }
    public IEnumerable<QuestionState> ToMark => Questions.Where(question => question.NeedsMark);

    public DateTime? DeadlineUtc => Quiz.Exam is { SuggestedMinutes: > 0 } exam
        ? StartedAtUtc.AddMinutes(exam.SuggestedMinutes)
        : null;

    public void Answer(int index, string? response)
    {
        var question = Questions[index];
        if (question.IsChecked)
            return;
        question.Response = response;
        question.Credit = question.Problem.Type == ProblemType.Written
            ? null
            : AnswerChecker.IsCorrect(question.Problem, response) ? 1 : 0;
    }

    /// <summary>Locks the answer so its solution can be shown.</summary>
    public void Check(int index) => Questions[index].IsChecked = true;

    public void Mark(int index, double credit)
    {
        var question = Questions[index];
        if (question.Problem.Type != ProblemType.Written)
            throw new InvalidOperationException("Only written answers are marked by hand.");
        if (!AnswerChecker.WrittenMarks.Contains(credit))
            throw new ArgumentOutOfRangeException(nameof(credit));
        question.Credit = credit;
    }

    public QuizScore GetScore()
    {
        var rules = Quiz.Exam ?? new ExamBlueprint { WrittenWeight = 1 };
        double choice = 0, open = 0, maximum = 0, credit = 0;
        int correct = 0, wrong = 0, skipped = 0;

        foreach (var question in Questions)
        {
            var weight = question.Problem.Type == ProblemType.Written ? rules.WrittenWeight : 1;
            var earned = question.IsAnswered ? question.Credit ?? 0 : 0;
            maximum += weight;
            credit += earned;

            if (!question.IsAnswered) skipped++;
            else if (earned >= 1) correct++;
            else if (earned <= 0) wrong++;

            if (question.Problem.Type != ProblemType.Choice)
                open += earned * weight;
            else if (question.IsAnswered)
                choice += earned > 0 ? 1 : -rules.WrongChoicePenalty;
        }

        // With a full set of tasks this equals the published formulas:
        // 100/29, 100/32 (= 25/8) and 100/33 times the weighted sum of marks.
        var score = maximum == 0 ? 0 : 100 * (Math.Max(choice, 0) + open) / maximum;
        return new QuizScore(Math.Round(score, 1, MidpointRounding.AwayFromZero), correct, wrong, skipped, credit, Questions.Count);
    }
}
