using MathGuide.Practice;

namespace MathGuide.Content;

/// <summary>Finds mistakes in content files that JSON parsing alone cannot catch.</summary>
public static class ContentValidator
{
    public static IReadOnlyList<string> Validate(ContentLibrary library)
    {
        var errors = new List<string>();

        foreach (var file in library.Grades)
            if (file.Grade is < 1 or > 11)
                errors.Add($"Grade {file.Grade} is outside 1–11.");

        foreach (var exam in library.Index.Exams)
            if (string.IsNullOrWhiteSpace(exam.Source))
                errors.Add($"{exam.Id}: an exam format needs a source.");

        foreach (var (_, topic) in library.AllTopics)
        {
            if (library.FindSection(topic.Section) is null)
                errors.Add($"{topic.Id}: unknown section '{topic.Section}'.");
            if (topic.Subtopics.Count == 0)
                errors.Add($"{topic.Id}: has no subtopics.");
            foreach (var document in topic.Documents.Where(id => library.FindDocument(id) is null))
                errors.Add($"{topic.Id}: unknown document '{document}'.");

            CheckText(topic.Id, "title", topic.Title, errors);
            CheckText(topic.Id, "summary", topic.Summary, errors);

            foreach (var subtopic in topic.Subtopics)
            {
                CheckText(subtopic.Id, "title", subtopic.Title, errors);
                CheckVerification(subtopic.Id, subtopic.Verification, errors);
                if (subtopic.Blocks.Count == 0)
                    errors.Add($"{subtopic.Id}: has no theory.");
                foreach (var block in subtopic.Blocks)
                    CheckText(subtopic.Id, "block", block.Text, errors);
            }

            foreach (var problem in topic.Problems)
                CheckProblem(topic, problem, errors);
        }

        foreach (var duplicate in library.AllTopics.SelectMany(entry => entry.Topic.Subtopics)
                     .GroupBy(subtopic => subtopic.Id).Where(group => group.Count() > 1))
            errors.Add($"Duplicate subtopic id '{duplicate.Key}'.");

        return errors;
    }

    private static void CheckProblem(Topic topic, Problem problem, List<string> errors)
    {
        CheckText(problem.Id, "prompt", problem.Prompt, errors);
        CheckText(problem.Id, "answer", problem.Answer, errors);
        CheckVerification(problem.Id, problem.Verification, errors);

        if (!Enum.IsDefined(problem.Difficulty))
            errors.Add($"{problem.Id}: difficulty must be easy, medium or hard.");
        if (problem.SubtopicId is not null && topic.Subtopics.All(subtopic => subtopic.Id != problem.SubtopicId))
            errors.Add($"{problem.Id}: subtopic '{problem.SubtopicId}' is not in this topic.");
        if (problem.Hints.Count == 0)
            errors.Add($"{problem.Id}: needs at least one hint.");
        if (problem.Steps.Count == 0)
            errors.Add($"{problem.Id}: needs solution steps.");
        foreach (var hint in problem.Hints)
            CheckText(problem.Id, "hint", hint, errors);
        foreach (var step in problem.Steps)
        {
            CheckText(problem.Id, "step", step.Text, errors);
            if (step.Rule is not null)
                CheckText(problem.Id, "rule", step.Rule, errors);
        }

        switch (problem.Type)
        {
            case ProblemType.Choice:
                if (problem.Options.Count < 2)
                    errors.Add($"{problem.Id}: a choice problem needs options.");
                if (problem.CorrectOption is not { } correct || correct < 0 || correct >= problem.Options.Count)
                    errors.Add($"{problem.Id}: correctOption does not point at an option.");
                if (problem.Options.Select(option => option.Az).Distinct().Count() != problem.Options.Count)
                    errors.Add($"{problem.Id}: two options are the same.");
                foreach (var option in problem.Options)
                    CheckText(problem.Id, "option", option, errors);
                break;
            case ProblemType.Coded:
                if (problem.Answers.Count == 0)
                    errors.Add($"{problem.Id}: a coded problem needs an accepted answer.");
                foreach (var answer in problem.Answers.Where(answer => !AnswerChecker.IsWellFormed(answer)))
                    errors.Add($"{problem.Id}: accepted answer '{answer}' is not a number or a list of numbers.");
                break;
        }
    }

    private static void CheckVerification(string id, Verification verification, List<string> errors)
    {
        if (verification.Status == ReviewStatus.Reviewed &&
            (string.IsNullOrWhiteSpace(verification.ReviewedBy) || verification.ReviewedOn is null))
            errors.Add($"{id}: reviewed content needs reviewedBy and reviewedOn.");
        if (verification.Status == ReviewStatus.Official && string.IsNullOrWhiteSpace(verification.Source))
            errors.Add($"{id}: official content needs a source.");
    }

    private static void CheckText(string id, string field, LocalizedText text, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(text.Az))
            errors.Add($"{id}: {field} is empty.");
        foreach (var value in new[] { text.Az, text.Ru })
            if (value is not null && value.Replace("\\$", "").Count(c => c == '$') % 2 != 0)
                errors.Add($"{id}: {field} has an unclosed $ formula.");
    }
}
