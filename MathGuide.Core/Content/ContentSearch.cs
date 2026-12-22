using System.Text;

namespace MathGuide.Content;

public enum SearchHitKind { Topic, Problem }

public sealed record SearchHit(SearchHitKind Kind, string Id, int Grade, string Title, string Subtitle, int Score);

/// <summary>In-memory search over topics and problems in every supported language.</summary>
public sealed class ContentSearch
{
    private sealed record Document(SearchHitKind Kind, string Id, int Grade, string Key, string[] Title, string Body, Func<(string, string)> Describe);

    private readonly List<Document> _documents = [];

    public ContentSearch(ContentLibrary library)
    {
        foreach (var (grade, topic) in library.AllTopics)
        {
            var body = new StringBuilder();
            Append(body, topic.Summary);
            if (library.FindSection(topic.Section) is { } section)
                Append(body, section.Title);
            foreach (var subtopic in topic.Subtopics)
            {
                Append(body, subtopic.Title);
                foreach (var block in subtopic.Blocks)
                    Append(body, block.Text);
            }

            _documents.Add(new Document(SearchHitKind.Topic, topic.Id, grade, Fold(topic.Id), Titles(topic.Title),
                Fold(body.ToString()), () => (topic.Title.Current, topic.Summary.Current)));
        }

        foreach (var (grade, topic, problem) in library.AllProblems)
        {
            var body = new StringBuilder();
            Append(body, problem.Prompt);
            Append(body, topic.Title);
            _documents.Add(new Document(SearchHitKind.Problem, problem.Id, grade, Fold(problem.Id), [],
                Fold(body.ToString()), () => (MathText.ToPlain(problem.Prompt.Current), topic.Title.Current)));
        }
    }

    public IReadOnlyList<SearchHit> Search(string? query, int? grade = null, int limit = 50)
    {
        var folded = Fold(query ?? string.Empty);
        var words = folded.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
            return [];

        var hits = new List<SearchHit>();
        foreach (var document in _documents)
        {
            if (grade is not null && document.Grade != grade)
                continue;

            var score = Score(document, folded, words);
            if (score == 0)
                continue;

            var (title, subtitle) = document.Describe();
            hits.Add(new SearchHit(document.Kind, document.Id, document.Grade, title, MathText.ToPlain(subtitle), score));
        }

        return hits.OrderByDescending(hit => hit.Score).ThenBy(hit => hit.Kind).ThenBy(hit => hit.Grade).ThenBy(hit => hit.Id)
            .Take(limit).ToList();
    }

    /// <summary>
    /// Lower-cases and removes the Azerbaijani diacritics, so "ucbucaq" finds "Üçbucaq".
    /// Dotted and dotless i are treated as the same letter.
    /// </summary>
    public static string Fold(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var c in text.Trim().ToLowerInvariant())
        {
            result.Append(c switch
            {
                'ə' => 'e', 'ı' or 'İ' => 'i', 'ö' => 'o', 'ü' => 'u', 'ğ' => 'g', 'ş' => 's', 'ç' => 'c', 'ё' => 'е',
                '\n' or '\r' or '\t' => ' ',
                '\u0307' => '\0',
                _ => c
            });
        }
        return result.Replace("\0", "").ToString();
    }

    private static int Score(Document document, string query, string[] words)
    {
        if (document.Key == query)
            return 1000;

        var score = 0;
        foreach (var word in words)
        {
            if (document.Title.Any(title => HasWordStart(title, word)))
                score += 20;
            else if (document.Title.Any(title => title.Contains(word)))
                score += 10;
            else if (HasWordStart(document.Body, word))
                score += 4;
            else if (document.Body.Contains(word) || document.Key.Contains(word))
                score += 1;
            else
                return 0;
        }

        if (document.Title.Any(title => title.StartsWith(query, StringComparison.Ordinal)))
            score += 30;
        return score;
    }

    private static bool HasWordStart(string text, string word)
    {
        for (var at = text.IndexOf(word, StringComparison.Ordinal); at >= 0;
             at = text.IndexOf(word, at + 1, StringComparison.Ordinal))
            if (at == 0 || !char.IsLetterOrDigit(text[at - 1]))
                return true;
        return false;
    }

    private static string[] Titles(LocalizedText text) =>
        text.Ru is null ? [Fold(text.Az)] : [Fold(text.Az), Fold(text.Ru)];

    private static void Append(StringBuilder body, LocalizedText text)
    {
        body.Append(MathText.ToPlain(text.Az)).Append(' ');
        if (text.Ru is not null)
            body.Append(MathText.ToPlain(text.Ru)).Append(' ');
    }
}
