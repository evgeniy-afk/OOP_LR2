using System.Xml;
using System.Xml.Linq;
using ScheduleXmlCore.Models;

namespace ScheduleXmlCore.Services;

public static class XmlFieldLoader
{
    public static IReadOnlyList<FieldValues> Load(string xmlPath)
    {
        XDocument doc;
        try
        {
            doc = XDocument.Load(xmlPath);
        }
        catch (XmlException ex)
        {
            throw new InvalidDataException($"Файл не є коректним XML: {ex.Message}");
        }

        if (doc.Root?.Name.LocalName != ScheduleSchema.RootElement)
            throw new InvalidDataException($"Кореневий елемент має бути <{ScheduleSchema.RootElement}>");

        var lessons = doc.Root.Elements(ScheduleSchema.ItemElement).ToList();
        if (lessons.Count == 0)
            throw new InvalidDataException($"У файлі немає жодного елемента <{ScheduleSchema.ItemElement}>");

        var attributeFields = lessons.SelectMany(l => l.Attributes())
            .GroupBy(a => a.Name.LocalName)
            .Select(g => new FieldValues(g.Key, true, Distinct(g.Select(a => a.Value))));

        var elementFields = lessons.SelectMany(l => l.Elements())
            .GroupBy(e => e.Name.LocalName)
            .Select(g => new FieldValues(g.Key, false, Distinct(g.Select(e => e.Value.Trim()))));

        return elementFields.Concat(attributeFields).ToList();
    }

    private static IReadOnlyList<string> Distinct(IEnumerable<string> values) =>
        values.Where(v => v.Length > 0)
              .Distinct()
              .OrderBy(v => v, StringComparer.CurrentCulture)
              .ToList();
}
