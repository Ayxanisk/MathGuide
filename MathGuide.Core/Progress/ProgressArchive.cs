using System.Text.Json;
using MathGuide.Localization;

namespace MathGuide.Progress;

/// <summary>Everything one student has done, for backup or for sending to a server.</summary>
public sealed class ProgressArchive
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public DateTime ExportedAtUtc { get; set; }
    public List<QuizAttempt> Attempts { get; set; } = [];
    public List<AnswerRecord> Answers { get; set; } = [];
    public List<Bookmark> Bookmarks { get; set; } = [];
    public List<TopicVisit> Visits { get; set; } = [];

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    public static ProgressArchive FromJson(string json)
    {
        try
        {
            var archive = JsonSerializer.Deserialize<ProgressArchive>(json, Options);
            // A well-formed row has an id; without it rows would overwrite each other.
            if (archive is { Version: CurrentVersion, Attempts: not null, Answers: not null, Bookmarks: not null, Visits: not null } &&
                archive.Attempts.All(row => row.Id is { Length: > 0 }) &&
                archive.Answers.All(row => row.Id is { Length: > 0 } && row.Credit is >= 0 and <= 1) &&
                archive.Bookmarks.All(row => row.TargetId is { Length: > 0 }) &&
                archive.Visits.All(row => row.TopicId is { Length: > 0 }))
                return archive;
        }
        catch (Exception exception) when (exception is JsonException or NullReferenceException)
        {
        }
        throw new FormatException(L.T("Progress_BadArchive"));
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };
}

/// <summary>
/// Optional copy of progress outside the device. No implementation ships with the app;
/// sharing a backup file from the progress screen works without one.
/// </summary>
public interface IProgressSync
{
    Task PushAsync(ProgressArchive archive, CancellationToken ct = default);
    Task<ProgressArchive?> PullAsync(CancellationToken ct = default);
}
