namespace MathGuide.Progress;

public sealed record TopicAccuracy(string TopicId, int Answers, double Accuracy)
{
    /// <summary>Fewer answers than this say too little to call a topic weak.</summary>
    public const int MinimumAnswers = 3;
    public const double WeakBelow = 0.6;

    public bool IsWeak => Answers >= MinimumAnswers && Accuracy < WeakBelow;
}

/// <summary>Figures computed from the stored answers. Nothing here is saved separately.</summary>
public sealed record ProgressStatistics
{
    public const int WeeklyGoal = 500;
    private const int PointsPerLevel = 5;

    public int TotalAnswers { get; init; }
    public double Accuracy { get; init; }
    public int WeeklyPoints { get; init; }
    public int CurrentStreak { get; init; }
    public int BestStreak { get; init; }
    public IReadOnlyList<TopicAccuracy> Topics { get; init; } = [];
    public IEnumerable<TopicAccuracy> WeakTopics => Topics.Where(topic => topic.IsWeak).OrderBy(topic => topic.Accuracy);

    public static ProgressStatistics Compute(IReadOnlyCollection<AnswerRecord> answers, DateTime nowUtc, TimeZoneInfo zone)
    {
        if (answers.Count == 0)
            return new ProgressStatistics();

        var today = ToDay(nowUtc, zone);
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var (current, best) = Streaks(answers.Select(answer => ToDay(answer.AnsweredAtUtc, zone)), today);

        return new ProgressStatistics
        {
            TotalAnswers = answers.Count,
            Accuracy = answers.Average(answer => answer.Credit),
            WeeklyPoints = (int)Math.Round(answers
                .Where(answer => ToDay(answer.AnsweredAtUtc, zone) >= monday)
                .Sum(answer => answer.Credit * answer.Difficulty * PointsPerLevel)),
            CurrentStreak = current,
            BestStreak = best,
            Topics = answers.GroupBy(answer => answer.TopicId)
                .Select(group => new TopicAccuracy(group.Key, group.Count(), group.Average(answer => answer.Credit)))
                .OrderByDescending(topic => topic.Answers).ToList()
        };
    }

    /// <summary>A streak is still alive today if the student practised yesterday.</summary>
    private static (int Current, int Best) Streaks(IEnumerable<DateOnly> days, DateOnly today)
    {
        int run = 0, best = 0;
        DateOnly? previous = null;
        foreach (var day in days.Distinct().Order())
        {
            run = previous?.AddDays(1) == day ? run + 1 : 1;
            best = Math.Max(best, run);
            previous = day;
        }
        return (previous >= today.AddDays(-1) ? run : 0, best);
    }

    private static DateOnly ToDay(DateTime utc, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone));
}
