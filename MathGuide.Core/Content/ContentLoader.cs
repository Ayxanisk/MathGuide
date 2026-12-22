using System.Text.Json;
using System.Text.Json.Serialization;

namespace MathGuide.Content;

/// <summary>Opens content files. The app reads its package; tests read the folder on disk.</summary>
public interface IContentSource
{
    Task<Stream> OpenAsync(string relativePath, CancellationToken ct = default);
}

public sealed class FolderContentSource(string root) : IContentSource
{
    public Task<Stream> OpenAsync(string relativePath, CancellationToken ct = default) =>
        Task.FromResult<Stream>(File.OpenRead(Path.Combine(root, relativePath)));
}

public sealed class ContentException(string message, Exception? inner = null) : Exception(message, inner);

public static class ContentLoader
{
    public const int SchemaVersion = 1;
    public const string IndexPath = "content/index.json";

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // A misspelt field must fail the build's tests, not vanish from the app.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static async Task<ContentLibrary> LoadAsync(IContentSource source, CancellationToken ct = default)
    {
        var index = await ReadAsync<ContentIndex>(source, IndexPath, ct);
        CheckVersion(IndexPath, index.SchemaVersion);

        var grades = await Task.WhenAll(index.GradeFiles.Select(async path =>
        {
            var file = await ReadAsync<GradeFile>(source, path, ct);
            CheckVersion(path, file.SchemaVersion);
            return file;
        }));

        return new ContentLibrary(index, grades);
    }

    private static void CheckVersion(string path, int version)
    {
        if (version != SchemaVersion)
            throw new ContentException($"{path}: schema version {version} is not supported (expected {SchemaVersion}).");
    }

    private static async Task<T> ReadAsync<T>(IContentSource source, string path, CancellationToken ct)
    {
        try
        {
            await using var stream = await source.OpenAsync(path, ct);
            return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, ct)
                   ?? throw new ContentException($"{path} is empty.");
        }
        catch (JsonException exception)
        {
            throw new ContentException($"{path}: {exception.Message}", exception);
        }
    }
}
