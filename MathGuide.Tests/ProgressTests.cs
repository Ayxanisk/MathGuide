using MathGuide.Content;
using MathGuide.Practice;
using MathGuide.Progress;
using SQLite;
using static MathGuide.Tests.TestContent;

namespace MathGuide.Tests;

/// <summary>Uses a real SQLite file.</summary>
public sealed class ProgressTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc); // Wednesday
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"mathguide-{Guid.NewGuid():N}.db3");
    private SQLiteAsyncConnection _database = null!;
    private ProgressStore _store = null!;

    public Task InitializeAsync()
    {
        _database = new SQLiteAsyncConnection(_path);
        _store = new ProgressStore(_database);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _database.CloseAsync();
        File.Delete(_path);
    }

    [Fact]
    public async Task Quiz_is_saved_with_its_answers()
    {
        var session = new QuizSession(new Quiz
        {
            Grade = 7, Questions = [Entry(Choice("a")), Entry(Choice("b")), Entry(Choice("c"))]
        }, Now.AddMinutes(-5));
        session.Answer(0, "0");
        session.Answer(1, "2");
        await _store.SaveQuizAsync(1, session, Now);

        var attempt = Assert.Single(await _store.GetAttemptsAsync(1));
        Assert.Equal((3, 1, 33.3, 7), (attempt.QuestionCount, attempt.CorrectCount, attempt.Score, attempt.Grade));
        Assert.Equal(Now, attempt.FinishedAtUtc);
        Assert.Equal([1.0, 0.0], (await _store.GetAnswersAsync(1)).Select(answer => answer.Credit).OrderDescending());
        Assert.Empty(await _store.GetAttemptsAsync(2));
    }

    [Fact]
    public async Task Bookmarks_toggle_per_user()
    {
        Assert.True(await _store.ToggleBookmarkAsync(1, BookmarkKind.Topic, "t", Now));
        Assert.True(await _store.IsBookmarkedAsync(1, BookmarkKind.Topic, "t"));
        Assert.False(await _store.IsBookmarkedAsync(1, BookmarkKind.Problem, "t"));
        Assert.False(await _store.IsBookmarkedAsync(2, BookmarkKind.Topic, "t"));
        Assert.False(await _store.ToggleBookmarkAsync(1, BookmarkKind.Topic, "t", Now));
        Assert.Empty(await _store.GetBookmarksAsync(1));
    }

    [Fact]
    public async Task Recent_topics_are_newest_first_without_repeats()
    {
        await _store.RecordVisitAsync(0, "a", Now);
        await _store.RecordVisitAsync(0, "b", Now.AddMinutes(1));
        await _store.RecordVisitAsync(0, "a", Now.AddMinutes(2));
        Assert.Equal(["a", "b"], (await _store.GetRecentTopicsAsync(0, 5)).Select(visit => visit.TopicId));
    }

    [Fact]
    public async Task Archive_survives_a_round_trip_and_a_second_import()
    {
        await _store.SaveAnswerAsync(1, Entry(Choice("a")), "0", 1, Now);
        await _store.ToggleBookmarkAsync(1, BookmarkKind.Problem, "a", Now);
        await _store.RecordVisitAsync(1, "t", Now);
        var json = (await _store.ExportAsync(1, Now)).ToJson();

        await _store.ImportAsync(2, ProgressArchive.FromJson(json));
        await _store.ImportAsync(2, ProgressArchive.FromJson(json));

        var answer = Assert.Single(await _store.GetAnswersAsync(2));
        Assert.Equal(("a", 1.0, Now), (answer.ProblemId, answer.Credit, answer.AnsweredAtUtc));
        Assert.Single(await _store.GetBookmarksAsync(2));
        Assert.Single(await _store.GetRecentTopicsAsync(2, 5));
        Assert.Single(await _store.GetAnswersAsync(1));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"version":99}""")]
    [InlineData("""{"version":1,"answers":null}""")]
    [InlineData("""{"version":1,"answers":[null]}""")]
    [InlineData("""{"version":1,"answers":[{"id":"","credit":1}]}""")]
    [InlineData("""{"version":1,"answers":[{"id":"x","credit":50}]}""")]
    public void Damaged_archive_is_refused(string json) => Assert.Throws<FormatException>(() => ProgressArchive.FromJson(json));

    [Fact]
    public async Task New_account_takes_over_guest_progress()
    {
        await _store.SaveAnswerAsync(ProgressStore.GuestId, Entry(Choice("a")), "0", 1, Now);
        await _store.ClaimGuestProgressAsync(5);
        Assert.Single(await _store.GetAnswersAsync(5));
        Assert.Empty(await _store.GetAnswersAsync(ProgressStore.GuestId));
    }

    [Fact]
    public void Statistics_find_weak_topics_only_with_enough_answers()
    {
        var statistics = Compute(
            Answer("weak", 0), Answer("weak", 1), Answer("weak", 0),
            Answer("strong", 1), Answer("strong", 1), Answer("strong", 1),
            Answer("few", 0));
        Assert.Equal("weak", Assert.Single(statistics.WeakTopics).TopicId);
        Assert.Equal(4.0 / 7, statistics.Accuracy, 6);
    }

    [Theory]
    [InlineData(new[] { 0, 1, 2 }, 3, 3)]
    [InlineData(new[] { 1, 2 }, 2, 2)] // Practised yesterday: still alive.
    [InlineData(new[] { 2, 3, 4, 5 }, 0, 4)]
    [InlineData(new[] { 0, 2, 3, 4 }, 1, 3)]
    [InlineData(new[] { 0, 0, 0 }, 1, 1)]
    public void Streak_counts_days_in_a_row(int[] daysAgo, int current, int best)
    {
        var statistics = Compute(daysAgo.Select(days => Answer("t", 1, Now.AddDays(-days))).ToArray());
        Assert.Equal((current, best), (statistics.CurrentStreak, statistics.BestStreak));
    }

    [Fact]
    public void Days_follow_the_local_clock()
    {
        // 21:00 UTC is already the next day in Baku (UTC+4).
        var baku = TimeZoneInfo.CreateCustomTimeZone("baku", TimeSpan.FromHours(4), "baku", "baku");
        var answers = new[] { Answer("t", 1, new DateTime(2026, 12, 21, 21, 0, 0)), Answer("t", 1, new DateTime(2026, 12, 22, 21, 0, 0)) };
        Assert.Equal(2, ProgressStatistics.Compute(answers, Now, baku).CurrentStreak);
    }

    [Fact]
    public void Weekly_points_start_on_monday_and_grow_with_difficulty()
    {
        var sunday = Answer("t", 1, Now.AddDays(-3));
        var monday = Answer("t", 1, Now.AddDays(-2));
        monday.Difficulty = 3;
        Assert.Equal(15, Compute(sunday, monday).WeeklyPoints);
    }

    [Fact]
    public void No_answers_give_empty_statistics() => Assert.Equal(0, Compute().TotalAnswers);

    private static ProgressStatistics Compute(params AnswerRecord[] answers) =>
        ProgressStatistics.Compute(answers, Now, TimeZoneInfo.Utc);

    private static AnswerRecord Answer(string topic, double credit, DateTime? at = null) =>
        new() { TopicId = topic, Credit = credit, Difficulty = 1, AnsweredAtUtc = at ?? Now };
}
