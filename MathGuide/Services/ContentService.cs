using MathGuide.Content;

namespace MathGuide.Services;

public sealed class PackageContentSource : IContentSource
{
    public Task<Stream> OpenAsync(string relativePath, CancellationToken ct = default) =>
        FileSystem.OpenAppPackageFileAsync(relativePath);
}

/// <summary>Loads the bundled content once and shares it between screens.</summary>
public sealed class ContentService(IContentSource source)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private (ContentLibrary Library, ContentSearch Search)? _loaded;

    public async Task<ContentLibrary> GetLibraryAsync() => (await LoadAsync()).Library;

    public async Task<ContentSearch> GetSearchAsync() => (await LoadAsync()).Search;

    private async Task<(ContentLibrary Library, ContentSearch Search)> LoadAsync()
    {
        await _gate.WaitAsync();
        try
        {
            // Kept only on success, so "try again" really tries again.
            _loaded ??= await Task.Run(async () =>
            {
                var library = await ContentLoader.LoadAsync(source);
                return (library, new ContentSearch(library));
            });
            return _loaded.Value;
        }
        finally
        {
            _gate.Release();
        }
    }
}
