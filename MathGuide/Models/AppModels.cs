namespace MathGuide.Models;

/// <summary>Крупная карточка раздела на странице «Уроки».</summary>
public class MathSection
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public Brush Background { get; set; } = Brush.Default;
    /// <summary>Сдвиг карточки влево/вправо — даёт «лесенку», как в макете.</summary>
    public Thickness Offset { get; set; } = new(0);
}

/// <summary>Кнопка выбора класса.</summary>
public sealed record GradeChip(int Grade, string Title, bool IsSelected);

/// <summary>Карточка темы: в списках и в блоке «Продолжить».</summary>
public sealed record TopicCard
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public string Summary { get; init; } = "";
    public string Section { get; init; } = "";
    public string Meta { get; init; } = "";
    public double Progress { get; init; }
}

/// <summary>Строка со ссылкой на тему или задачу.</summary>
public sealed record LinkItem(string Id, string Title, string Subtitle, bool IsTopic = false);

/// <summary>Оценка письменного задания: доля балла и подпись.</summary>
public sealed record MarkChoice(double Value, string Title);

/// <summary>Пункт списка выбора: значение и подпись.</summary>
public sealed record Choice<T>(T Value, string Title)
{
    public override string ToString() => Title;
}
