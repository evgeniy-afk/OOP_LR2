using System.Xml.Linq;
using ScheduleXmlCore.Models;

namespace ScheduleXmlCore.Strategies;

public sealed class LinqSearchStrategy : IXmlSearchStrategy
{
    public string Name => "LINQ to XML (XDocument)";

    public IReadOnlyList<Lesson> Search(string xmlPath, SearchCriteria criteria)
    {
        var doc = XDocument.Load(xmlPath);
        IEnumerable<XElement> query = doc.Root?.Elements(ScheduleSchema.ItemElement)
                                      ?? Enumerable.Empty<XElement>();

        foreach (var filter in criteria.Filters)
        {
            var f = filter;
            query = f.IsAttribute
                ? query.Where(e => (string?)e.Attribute(f.Name) == f.Value)
                : query.Where(e => e.Elements(f.Name).Any(c => c.Value.Trim() == f.Value));
        }

        var lessons = query.Select(ToLesson);
        if (criteria.HasKeyword) lessons = lessons.Where(criteria.MatchesKeyword);
        return lessons.ToList();
    }

    private static Lesson ToLesson(XElement e) =>
        new(e.Attributes().ToDictionary(a => a.Name.LocalName, a => a.Value),
            e.Elements().GroupBy(c => c.Name.LocalName)
                        .ToDictionary(g => g.Key, g => g.First().Value.Trim()));

    public string DescribeQuery(SearchCriteria criteria)
    {
        var lines = new List<string> { $"doc.Root.Elements(\"{ScheduleSchema.ItemElement}\")" };
        foreach (var f in criteria.Filters)
            lines.Add(f.IsAttribute
                ? $"  .Where(e => (string)e.Attribute(\"{f.Name}\") == \"{f.Value}\")"
                : $"  .Where(e => e.Element(\"{f.Name}\").Value == \"{f.Value}\")");
        if (criteria.HasKeyword)
            lines.Add($"  .Where(будь-яке значення містить \"{criteria.Keyword.Trim()}\")");
        return "LINQ: " + string.Join("\n", lines);
    }
}
