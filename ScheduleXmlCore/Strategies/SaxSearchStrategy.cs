using System.Xml;
using ScheduleXmlCore.Models;

namespace ScheduleXmlCore.Strategies;

public sealed class SaxSearchStrategy : IXmlSearchStrategy
{
    public string Name => "SAX API (XmlReader)";

    public IReadOnlyList<Lesson> Search(string xmlPath, SearchCriteria criteria)
    {
        var result = new List<Lesson>();
        var settings = new XmlReaderSettings
        {
            IgnoreComments = true,
            IgnoreWhitespace = true,
            DtdProcessing = DtdProcessing.Prohibit,
        };

        using var reader = XmlReader.Create(xmlPath, settings);

        Dictionary<string, string>? attributes = null;
        Dictionary<string, string>? elements = null;
        string? currentChild = null;

        void Finish()
        {
            var lesson = new Lesson(attributes!, elements!);
            if (criteria.Matches(lesson)) result.Add(lesson);
            attributes = null;
            elements = null;
            currentChild = null;
        }

        while (reader.Read())
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Element when reader.Name == ScheduleSchema.ItemElement:
                    attributes = new Dictionary<string, string>();
                    elements = new Dictionary<string, string>();
                    while (reader.MoveToNextAttribute())
                        attributes[reader.Name] = reader.Value;
                    reader.MoveToElement();
                    if (reader.IsEmptyElement) Finish();
                    break;

                case XmlNodeType.Element when elements is not null:
                    currentChild = reader.Name;
                    if (reader.IsEmptyElement)
                    {
                        elements[currentChild] = "";
                        currentChild = null;
                    }
                    break;

                case XmlNodeType.Text or XmlNodeType.CDATA when elements is not null && currentChild is not null:
                    elements[currentChild] = reader.Value.Trim();
                    break;

                case XmlNodeType.EndElement when reader.Name == ScheduleSchema.ItemElement && elements is not null:
                    Finish();
                    break;

                case XmlNodeType.EndElement:
                    currentChild = null;
                    break;
            }
        }

        return result;
    }

    public string DescribeQuery(SearchCriteria criteria)
    {
        var parts = criteria.Filters.Select(f => $"{f.Name} = «{f.Value}»").ToList();
        if (criteria.HasKeyword) parts.Add($"будь-яке поле містить «{criteria.Keyword.Trim()}»");
        return "XmlReader: читаємо вузли <Lesson> потоком і відбираємо ті, де " +
               (parts.Count == 0 ? "умов немає (усі)" : string.Join(" І ", parts));
    }
}
