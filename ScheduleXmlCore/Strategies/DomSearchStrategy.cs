using System.Xml;
using ScheduleXmlCore.Models;

namespace ScheduleXmlCore.Strategies;

public sealed class DomSearchStrategy : IXmlSearchStrategy
{
    public string Name => "DOM API (XmlDocument + XPath)";

    public IReadOnlyList<Lesson> Search(string xmlPath, SearchCriteria criteria)
    {
        var doc = new XmlDocument();
        doc.Load(xmlPath);

        var result = new List<Lesson>();
        var nodes = doc.SelectNodes(BuildXPath(criteria));
        if (nodes is null) return result;

        foreach (XmlElement node in nodes.OfType<XmlElement>())
        {
            var attributes = node.Attributes.Cast<XmlAttribute>().ToDictionary(a => a.Name, a => a.Value);
            var elements = new Dictionary<string, string>();
            foreach (XmlElement child in node.ChildNodes.OfType<XmlElement>())
                elements[child.Name] = child.InnerText.Trim();

            var lesson = new Lesson(attributes, elements);
            if (criteria.MatchesKeyword(lesson)) result.Add(lesson);
        }
        return result;
    }

    public static string BuildXPath(SearchCriteria criteria)
    {
        string path = $"/{ScheduleSchema.RootElement}/{ScheduleSchema.ItemElement}";
        if (criteria.Filters.Count == 0) return path;

        var conditions = criteria.Filters.Select(f =>
            $"{(f.IsAttribute ? "@" : "")}{f.Name}={XPathLiteral(f.Value)}");
        return $"{path}[{string.Join(" and ", conditions)}]";
    }

    public static string XPathLiteral(string value)
    {
        if (!value.Contains('\'')) return $"'{value}'";
        if (!value.Contains('"')) return $"\"{value}\"";
        var parts = value.Split('\'').Select(p => $"'{p}'");
        return $"concat({string.Join(", \"'\", ", parts)})";
    }

    public string DescribeQuery(SearchCriteria criteria) =>
        "XPath: " + BuildXPath(criteria) +
        (criteria.HasKeyword ? $"\nдалі фільтр за ключовим словом «{criteria.Keyword.Trim()}»" : "");
}
