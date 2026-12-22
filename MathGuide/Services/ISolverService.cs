using MathGuide.Content;
using MathGuide.Solving;
using Plugin.Maui.OCR;

namespace MathGuide.Services;

public interface ISolverService
{
    /// <summary>Looks the question up in the problem bank, then calculates it.</summary>
    Task<LookupResult> SolveTextAsync(string question, CancellationToken ct = default);

    /// <summary>Reads the text of a photographed problem, so the student can correct it before solving.</summary>
    Task<string> RecognizeAsync(Stream photo, CancellationToken ct = default);
}

public sealed class SolverService(ContentService content, IOcrService ocr, IServiceProvider services) : ISolverService
{
    public async Task<LookupResult> SolveTextAsync(string question, CancellationToken ct = default)
    {
        var library = await content.GetLibraryAsync();
        var assistant = services.GetService<ISolutionAssistant>();
        return await new SolutionLookup(library, assistant).FindAsync(question, ct);
    }

    public async Task<string> RecognizeAsync(Stream photo, CancellationToken ct = default)
    {
        using var memory = new MemoryStream();
        await photo.CopyToAsync(memory, ct);
        await ocr.InitAsync(ct);
        var result = await ocr.RecognizeTextAsync(memory.ToArray(), ct: ct);

        if (!result.Success || string.IsNullOrWhiteSpace(result.AllText))
            throw new MathInputException("Calc_NothingRecognized");
        return result.AllText.Replace('\r', ' ').Replace('\n', ' ').Trim();
    }
}
