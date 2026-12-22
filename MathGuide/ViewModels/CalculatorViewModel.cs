using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MathGuide.Localization;
using MathGuide.Models;
using MathGuide.Services;
using MathGuide.Solving;

namespace MathGuide.ViewModels;

public partial class CalculatorViewModel(ISolverService solver) : ObservableObject
{
    [ObservableProperty] private string _question = "";
    [ObservableProperty] private bool _isWorking;
    [ObservableProperty] private ImageSource? _photo;
    [ObservableProperty] private bool _hasPhoto;
    [ObservableProperty] private string? _message;
    [ObservableProperty] private bool _hasMessage;
    [ObservableProperty] private bool _hasResult;
    [ObservableProperty] private string _origin = "";
    [ObservableProperty] private string _recognized = "";
    [ObservableProperty] private string _answer = "";
    [ObservableProperty] private IReadOnlyList<string> _steps = [];

    public IReadOnlyList<LinkItem> Faq { get; } =
    [
        new("g08-quadratic-equations", L.T("Faq_Quadratic"), ""),
        new("g09-progressions", L.T("Faq_Sum"), ""),
        new("g08-areas-similarity", L.T("Faq_Trapezoid"), ""),
        new("g10-trig-identities", L.T("Faq_Trig"), "")
    ];

    partial void OnMessageChanged(string? value) => HasMessage = value is not null;

    [RelayCommand]
    private Task OpenFaqAsync(string id) => Nav.TopicAsync(id);

    [RelayCommand]
    private Task SolveAsync() => RunAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(Question))
            throw new MathInputException("Solver_Empty");

        var found = await solver.SolveTextAsync(Question.Trim());
        if (found.Problem is { } entry)
        {
            await Nav.ProblemAsync(entry.Problem.Id);
            return;
        }

        var solution = found.Solution!;
        Origin = L.T($"Origin_{found.Origin}");
        Recognized = L.T("Calc_Question", solution.Recognized);
        Answer = solution.Answer;
        Steps = solution.Steps.Select((step, index) => $"{index + 1}. {step}").ToList();
        HasResult = true;
    });

    [RelayCommand]
    private Task TakePhotoAsync() => RunAsync(async () =>
    {
        if (!MediaPicker.Default.IsCaptureSupported)
            throw new MathInputException("Calc_NoCamera");
        await ReadPhotoAsync(await MediaPicker.Default.CapturePhotoAsync());
    });

    [RelayCommand]
    private Task PickPhotoAsync() => RunAsync(async () => await ReadPhotoAsync(await MediaPicker.Default.PickPhotoAsync()));

    /// <summary>Puts the recognised text into the field; the student checks it before solving.</summary>
    private async Task ReadPhotoAsync(FileResult? photo)
    {
        if (photo is null)
            return;

        using var memory = new MemoryStream();
        await using (var source = await photo.OpenReadAsync())
            await source.CopyToAsync(memory);
        var bytes = memory.ToArray();
        Photo = ImageSource.FromStream(() => new MemoryStream(bytes));
        HasPhoto = true;

        Question = await solver.RecognizeAsync(new MemoryStream(bytes));
        Message = L.T("Calc_CheckText");
    }

    private async Task RunAsync(Func<Task> work)
    {
        if (IsWorking)
            return;
        IsWorking = true;
        HasResult = false;
        Message = null;
        try
        {
            await work();
        }
        catch (MathInputException exception)
        {
            Message = exception.Message;
        }
        catch (PermissionException)
        {
            Message = L.T("Calc_NoPermission");
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            Message = L.T("Common_Failed");
        }
        finally
        {
            IsWorking = false;
        }
    }
}
