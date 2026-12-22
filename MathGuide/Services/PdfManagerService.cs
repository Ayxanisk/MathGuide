namespace MathGuide.Services;

public sealed class PdfManagerService
{
    /// <summary>Copies a bundled PDF to the cache, because other apps cannot open files inside the package.</summary>
    public async Task<string> GetPdfFilePathAsync(string packagePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(packagePath))
            throw new ArgumentException("PDF path is empty.", nameof(packagePath));

        // The build number is in the folder name so that an app update replaces old copies.
        var folder = Path.Combine(FileSystem.CacheDirectory, $"pdf-{AppInfo.Current.BuildString}");
        var cachePath = Path.Combine(folder, packagePath.Replace('/', '_'));
        if (File.Exists(cachePath))
            return cachePath;

        Directory.CreateDirectory(folder);
        var partialPath = cachePath + ".part";
        await using (var source = await FileSystem.OpenAppPackageFileAsync(packagePath))
        await using (var destination = File.Create(partialPath))
            await source.CopyToAsync(destination, ct);
        File.Move(partialPath, cachePath, overwrite: true);
        return cachePath;
    }
}
