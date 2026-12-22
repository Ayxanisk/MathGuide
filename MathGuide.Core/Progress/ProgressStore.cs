using MathGuide.Practice;
using MathGuide.Content;
using SQLite;

namespace MathGuide.Progress;

/// <summary>Student progress in SQLite. User id 0 is the guest.</summary>
public sealed class ProgressStore(SQLiteAsyncConnection database)
{
    public const int GuestId = 0;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _ready;

    /// <summary>Raised after anything is written, so open screens can refresh.</summary>
    public event EventHandler? Changed;

    public async Task<string> SaveQuizAsync(int userId, QuizSession session, DateTime finishedAtUtc)
    {
        await InitializeAsync();
        var score = session.GetScore();
        var id = NewId();
        var attempt = new QuizAttempt
        {
            Key = Key(userId, id),
            UserId = userId,
            Id = id,
            Mode = session.Quiz.Mode.ToString(),
            Grade = session.Quiz.Grade,
            TopicId = session.Quiz.TopicId,
            ExamId = session.Quiz.Exam?.Id,
            StartedAtUtc = session.StartedAtUtc,
            FinishedAtUtc = finishedAtUtc,
            QuestionCount = score.Total,
            CorrectCount = score.Correct,
            Score = score.Score
        };
        // Skipped questions say nothing about what the student knows, so they are not stored as answers.
        var answers = session.Questions.Where(question => question.IsAnswered)
            .Select(question => NewAnswer(userId, id, question.Entry, question.Response!, question.Credit ?? 0, finishedAtUtc))
            .ToList();

        await database.RunInTransactionAsync(connection =>
        {
            connection.Insert(attempt);
            connection.InsertAll(answers, runInTransaction: false);
        });
        Changed?.Invoke(this, EventArgs.Empty);
        return id;
    }

    public async Task SaveAnswerAsync(int userId, ProblemEntry entry, string response, double credit, DateTime answeredAtUtc)
    {
        await InitializeAsync();
        await database.InsertAsync(NewAnswer(userId, null, entry, response, credit, answeredAtUtc));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public async Task<IReadOnlyList<QuizAttempt>> GetAttemptsAsync(int userId, int limit = int.MaxValue)
    {
        await InitializeAsync();
        return await database.Table<QuizAttempt>().Where(row => row.UserId == userId)
            .OrderByDescending(row => row.FinishedAtUtc).Take(limit).ToListAsync();
    }

    public async Task<IReadOnlyList<AnswerRecord>> GetAnswersAsync(int userId)
    {
        await InitializeAsync();
        return await database.Table<AnswerRecord>().Where(row => row.UserId == userId)
            .OrderBy(row => row.AnsweredAtUtc).ToListAsync();
    }

    public async Task<IReadOnlyList<Bookmark>> GetBookmarksAsync(int userId)
    {
        await InitializeAsync();
        return await database.Table<Bookmark>().Where(row => row.UserId == userId)
            .OrderByDescending(row => row.CreatedAtUtc).ToListAsync();
    }

    public async Task<bool> IsBookmarkedAsync(int userId, BookmarkKind kind, string targetId)
    {
        await InitializeAsync();
        return await database.FindAsync<Bookmark>(BookmarkKey(userId, kind, targetId)) is not null;
    }

    /// <summary>Adds or removes the bookmark and returns whether it is now set.</summary>
    public async Task<bool> ToggleBookmarkAsync(int userId, BookmarkKind kind, string targetId, DateTime nowUtc)
    {
        await InitializeAsync();
        var key = BookmarkKey(userId, kind, targetId);
        var removed = await database.DeleteAsync<Bookmark>(key) > 0;
        if (!removed)
            await database.InsertAsync(new Bookmark
            {
                Key = key, UserId = userId, Kind = kind, TargetId = targetId, CreatedAtUtc = nowUtc
            });
        Changed?.Invoke(this, EventArgs.Empty);
        return !removed;
    }

    public async Task RecordVisitAsync(int userId, string topicId, DateTime nowUtc)
    {
        await InitializeAsync();
        await database.InsertOrReplaceAsync(new TopicVisit
        {
            Key = Key(userId, topicId), UserId = userId, TopicId = topicId, LastOpenedAtUtc = nowUtc
        });
    }

    public async Task<IReadOnlyList<TopicVisit>> GetRecentTopicsAsync(int userId, int limit)
    {
        await InitializeAsync();
        return await database.Table<TopicVisit>().Where(row => row.UserId == userId)
            .OrderByDescending(row => row.LastOpenedAtUtc).Take(limit).ToListAsync();
    }

    /// <summary>Gives a new account what the student did as a guest.</summary>
    public async Task ClaimGuestProgressAsync(int userId)
    {
        await ImportAsync(userId, await ExportAsync(GuestId, DateTime.UtcNow));
        await ClearAsync(GuestId);
    }

    public async Task ClearAsync(int userId)
    {
        await InitializeAsync();
        await database.RunInTransactionAsync(connection =>
        {
            connection.Table<QuizAttempt>().Delete(row => row.UserId == userId);
            connection.Table<AnswerRecord>().Delete(row => row.UserId == userId);
            connection.Table<Bookmark>().Delete(row => row.UserId == userId);
            connection.Table<TopicVisit>().Delete(row => row.UserId == userId);
        });
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public async Task<ProgressArchive> ExportAsync(int userId, DateTime nowUtc)
    {
        await InitializeAsync();
        return new ProgressArchive
        {
            ExportedAtUtc = nowUtc,
            Attempts = [.. await GetAttemptsAsync(userId)],
            Answers = [.. await GetAnswersAsync(userId)],
            Bookmarks = [.. await GetBookmarksAsync(userId)],
            Visits = [.. await GetRecentTopicsAsync(userId, int.MaxValue)]
        };
    }

    /// <summary>Merges an archive. Importing the same archive twice changes nothing.</summary>
    public async Task ImportAsync(int userId, ProgressArchive archive)
    {
        await InitializeAsync();
        foreach (var row in archive.Attempts) (row.UserId, row.Key) = (userId, Key(userId, row.Id));
        foreach (var row in archive.Answers) (row.UserId, row.Key) = (userId, Key(userId, row.Id));
        foreach (var row in archive.Bookmarks) (row.UserId, row.Key) = (userId, BookmarkKey(userId, row.Kind, row.TargetId));
        foreach (var row in archive.Visits) (row.UserId, row.Key) = (userId, Key(userId, row.TopicId));

        await database.RunInTransactionAsync(connection =>
        {
            foreach (var row in archive.Attempts.Cast<object>().Concat(archive.Answers).Concat(archive.Bookmarks))
                connection.Insert(row, "OR IGNORE");
            foreach (var row in archive.Visits)
                if (connection.Find<TopicVisit>(row.Key) is not { } known || known.LastOpenedAtUtc < row.LastOpenedAtUtc)
                    connection.InsertOrReplace(row);
        });
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task InitializeAsync()
    {
        if (_ready)
            return;
        await _gate.WaitAsync();
        try
        {
            if (_ready)
                return;
            await database.CreateTablesAsync(CreateFlags.None,
                typeof(QuizAttempt), typeof(AnswerRecord), typeof(Bookmark), typeof(TopicVisit));
            _ready = true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static AnswerRecord NewAnswer(int userId, string? attemptId, ProblemEntry entry, string response, double credit, DateTime at)
    {
        var id = NewId();
        return new AnswerRecord
        {
            Key = Key(userId, id), UserId = userId, Id = id, AttemptId = attemptId,
            ProblemId = entry.Problem.Id, TopicId = entry.Topic.Id, Grade = entry.Grade,
            Difficulty = (int)entry.Problem.Difficulty, Credit = credit, Response = response, AnsweredAtUtc = at
        };
    }

    private static string NewId() => Guid.NewGuid().ToString("N");
    private static string Key(int userId, string id) => $"{userId}:{id}";
    private static string BookmarkKey(int userId, BookmarkKind kind, string targetId) => $"{userId}:{kind}:{targetId}";
}
