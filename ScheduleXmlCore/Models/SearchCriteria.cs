namespace ScheduleXmlCore.Models;

public sealed record SearchFilter(string Name, bool IsAttribute, string Value);

public sealed class SearchCriteria
{
    public List<SearchFilter> Filters { get; } = new();

    public string Keyword { get; set; } = "";

    public bool HasKeyword => !string.IsNullOrWhiteSpace(Keyword);

    public bool MatchesFilters(Lesson lesson) =>
        Filters.All(f => (f.IsAttribute ? lesson.Attributes : lesson.Elements)
                         .TryGetValue(f.Name, out var v) && v == f.Value);

    public bool MatchesKeyword(Lesson lesson) =>
        !HasKeyword || lesson.AllValues.Any(v =>
            v.Contains(Keyword.Trim(), StringComparison.CurrentCultureIgnoreCase));

    public bool Matches(Lesson lesson) => MatchesFilters(lesson) && MatchesKeyword(lesson);
}
