using MathGuide.Content;
using MathGuide.Practice;
using static MathGuide.Tests.TestContent;

namespace MathGuide.Tests;

public class PracticeTests
{
    [Theory]
    [InlineData("1/2", "0,5", true)]
    [InlineData("1/2", " 0.50 ", true)]
    [InlineData("1/2", "2/4", true)]
    [InlineData("5.15", "5,15", true)]
    [InlineData("-6", "−6", true)]
    [InlineData("3; 4", "4;3", true)]
    [InlineData("3; 4", "x1=3; x2 = 4", true)]
    [InlineData("3; 4", "3", false)]
    [InlineData("60", "60°", true)]
    [InlineData("89999", "89 999", true)]
    [InlineData("1/3", "0,33", false)]
    [InlineData("5", "1/0", false)]
    [InlineData("5", "beş", false)]
    [InlineData("5", "", false)]
    [InlineData("5", null, false)]
    public void Coded_answers_compare_by_value(string accepted, string? response, bool expected) =>
        Assert.Equal(expected, AnswerChecker.IsCorrect(Coded("a", accepted), response));

    [Fact]
    public async Task Every_shipped_answer_is_accepted()
    {
        foreach (var entry in (await LoadAsync()).AllProblems)
        {
            var problem = entry.Problem;
            var response = problem.Type switch
            {
                ProblemType.Choice => problem.CorrectOption.ToString(),
                ProblemType.Coded => problem.Answers[0],
                _ => null
            };
            if (response is not null)
                Assert.True(AnswerChecker.IsCorrect(problem, response), problem.Id);
            if (problem.Type == ProblemType.Choice)
                Assert.Equal(problem.Answer, problem.Options[problem.CorrectOption!.Value]);
        }
    }

    [Theory]
    [InlineData("graduation-9", 15, 6, 4)]
    [InlineData("graduation-11", 13, 5, 7)]
    [InlineData("blok", 22, 5, 3)]
    public async Task Exam_has_the_published_number_of_tasks(string id, int choice, int coded, int written)
    {
        var library = await LoadAsync();
        var exam = library.FindExam(id)!;
        var quiz = new QuizBuilder(library, new Random(1)).BuildExam(exam);

        Assert.Equal(0, quiz.Missing);
        Assert.Equal((choice, coded, written), (Count(ProblemType.Choice), Count(ProblemType.Coded), Count(ProblemType.Written)));
        Assert.Equal(quiz.Questions.Count, quiz.Questions.Select(entry => entry.Problem.Id).Distinct().Count());
        Assert.All(quiz.Questions, entry => Assert.InRange(entry.Grade, exam.MinGrade, exam.MaxGrade));

        int Count(ProblemType type) => quiz.Questions.Count(entry => entry.Problem.Type == type);
    }

    [Fact]
    public async Task Exam_reports_what_the_bank_cannot_supply()
    {
        var library = await LoadAsync();
        var quiz = new QuizBuilder(library).BuildExam(library.FindExam("blok")!, verifiedOnly: true);
        Assert.Empty(quiz.Questions); // Everything that ships is still a draft.
        Assert.Equal(30, quiz.Missing);
    }

    [Fact]
    public void Practice_spreads_over_topics()
    {
        var library = Library(
            ("a", 5, [Choice("a1"), Choice("a2"), Choice("a3")]), ("b", 5, [Choice("b1")]), ("c", 5, [Choice("c1")]));
        for (var seed = 0; seed < 20; seed++)
        {
            var quiz = new QuizBuilder(library, new Random(seed)).BuildPractice(new ProblemFilter { Grade = 5 }, 3);
            Assert.Equal(["a", "b", "c"], quiz.Questions.Select(entry => entry.Topic.Id).Order());
        }
    }

    /// <summary>25/8·(2w + c + q) for grade 11, 100/29·(2w + c + q) for grade 9 and
    /// ((q − wrong/4) + c + 2w)·100/33 for the blok exam.</summary>
    [Theory]
    [InlineData("graduation-11", 10, 3, 4, 2, 56.3)]
    [InlineData("graduation-9", 12, 3, 5, 3, 79.3)]
    [InlineData("blok", 14, 8, 4, 2, 60.6)]
    public async Task Exam_score_follows_the_published_formula(string id, int right, int wrong, int coded, int written, double expected)
    {
        var exam = (await LoadAsync()).FindExam(id)!;
        var session = Start(exam, exam.Choice, exam.Coded, exam.Written);
        for (var i = 0; i < right; i++) session.Answer(i, "0");
        for (var i = right; i < right + wrong; i++) session.Answer(i, "1");
        for (var i = 0; i < coded; i++) session.Answer(exam.Choice + i, "7");
        for (var i = 0; i < written; i++)
        {
            session.Answer(exam.Choice + exam.Coded + i, "done");
            session.Mark(exam.Choice + exam.Coded + i, 1);
        }

        var formula = 100 * (right - wrong * exam.WrongChoicePenalty + coded + 2 * written) /
                      (exam.Choice + exam.Coded + 2 * exam.Written);
        Assert.Equal(expected, Math.Round(formula, 1, MidpointRounding.AwayFromZero), 3);
        Assert.Equal(expected, session.GetScore().Score, 3);
    }

    [Fact]
    public void Blok_penalty_never_reaches_the_open_tasks()
    {
        var exam = new ExamBlueprint { Choice = 2, Coded = 2, WrongChoicePenalty = 0.25 };
        var session = Start(exam, 2, 2, 0);
        session.Answer(0, "1");
        session.Answer(1, "1");
        session.Answer(2, "7");
        Assert.Equal(25, session.GetScore().Score);
    }

    [Fact]
    public void Written_marks_give_part_credit()
    {
        var session = Start(null, 0, 0, 2);
        session.Answer(0, "done");
        Assert.Single(session.ToMark);
        session.Mark(0, 0.5);
        Assert.Empty(session.ToMark);
        var score = session.GetScore();
        Assert.Equal((25, 0, 0, 1), (score.Score, score.Correct, score.Wrong, score.Skipped));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.Mark(0, 0.9));
    }

    [Fact]
    public void Checked_answers_cannot_be_changed_and_cleared_ones_are_skipped()
    {
        var session = Start(null, 2, 0, 0);
        session.Answer(0, "1");
        session.Check(0);
        session.Answer(0, "0");
        session.Answer(1, "0");
        session.Answer(1, null);
        var score = session.GetScore();
        Assert.Equal((0, 0, 1, 1), (score.Score, score.Correct, score.Wrong, score.Skipped));
    }

    [Fact]
    public void Empty_quiz_scores_zero() => Assert.Equal(0, Start(null, 0, 0, 0).GetScore().Score);

    private static QuizSession Start(ExamBlueprint? exam, int choice, int coded, int written)
    {
        var questions = Enumerable.Range(0, choice).Select(i => Choice($"q{i}"))
            .Concat(Enumerable.Range(0, coded).Select(i => Coded($"c{i}", "7")))
            .Concat(Enumerable.Range(0, written).Select(i => Written($"w{i}")))
            .Select(problem => Entry(problem)).ToList();
        return new QuizSession(new Quiz { Exam = exam, Questions = questions }, DateTime.UtcNow);
    }
}
