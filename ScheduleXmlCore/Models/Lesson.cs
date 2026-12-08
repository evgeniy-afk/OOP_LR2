using System.Text;
using System.Xml.Linq;

namespace ScheduleXmlCore.Models;

public sealed class Lesson
{
    public IReadOnlyDictionary<string, string> Attributes { get; }
    public IReadOnlyDictionary<string, string> Elements { get; }

    public Lesson(IDictionary<string, string> attributes, IDictionary<string, string> elements)
    {
        Attributes = new Dictionary<string, string>(attributes);
        Elements = new Dictionary<string, string>(elements);
    }

    public string Get(string name) =>
        Attributes.TryGetValue(name, out var a) ? a :
        Elements.TryGetValue(name, out var e) ? e : "";

    public IEnumerable<string> AllValues => Attributes.Values.Concat(Elements.Values);

    public XElement ToXElement() =>
        new(ScheduleSchema.ItemElement,
            Attributes.Select(p => new XAttribute(p.Key, p.Value)),
            Elements.Select(p => new XElement(p.Key, p.Value)));

    public override string ToString()
    {
        var sb = new StringBuilder();
        foreach (var (name, value) in Elements.Concat(Attributes))
            sb.AppendLine($"{ScheduleSchema.DisplayName(name)}: {value}");
        return sb.ToString().TrimEnd();
    }
}
