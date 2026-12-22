using MathGuide.Models;

namespace MathGuide.Controls;

/// <summary>A horizontal row of grade buttons that keeps the selected grade in view.</summary>
public sealed class ChipScrollView : ScrollView
{
    public ChipScrollView()
    {
        Orientation = ScrollOrientation.Horizontal;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Never;
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(Content) && Content is Layout row)
            row.ChildAdded += (_, e) => ShowWhenSelected(e.Element);
    }

    // The button has a position only after its first layout pass.
    private void ShowWhenSelected(Element element)
    {
        if (element is not VisualElement { BindingContext: GradeChip { IsSelected: true } } chip)
            return;

        chip.SizeChanged += OnSized;

        void OnSized(object? sender, EventArgs e)
        {
            chip.SizeChanged -= OnSized;
            Dispatcher.Dispatch(async () =>
            {
                if (chip.Parent is not null)
                    await ScrollToAsync(chip, ScrollToPosition.Center, false);
            });
        }
    }
}
