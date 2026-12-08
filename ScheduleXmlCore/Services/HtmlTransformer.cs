using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;
using ScheduleXmlCore.Models;

namespace ScheduleXmlCore.Services;

public static class HtmlTransformer
{
    public static XDocument ToScheduleDocument(IEnumerable<Lesson> lessons) =>
        new(new XElement(ScheduleSchema.RootElement, lessons.Select(l => l.ToXElement())));

    public static void Transform(XDocument xml, string xslText, Stream output)
    {
        var xslt = new XslCompiledTransform();
        using (var xslReader = XmlReader.Create(new StringReader(xslText)))
            xslt.Load(xslReader);

        using var xmlReader = xml.CreateReader();
        using var writer = XmlWriter.Create(output, xslt.OutputSettings);
        xslt.Transform(xmlReader, writer);
    }
}
