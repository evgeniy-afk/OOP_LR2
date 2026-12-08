using System.Xml.Linq;
using ScheduleXmlCore.Models;
using ScheduleXmlCore.Strategies;

namespace ScheduleXmlCore.Services;

public sealed class ScheduleService
{
    private readonly XmlSearchContext _context = new(SearchStrategyFactory.Create(SearchMethod.Linq));

    public string? FilePath { get; private set; }
    public IReadOnlyList<FieldValues> Fields { get; private set; } = Array.Empty<FieldValues>();
    public IReadOnlyList<Lesson>? LastResults { get; private set; }
    public string LastQuery { get; private set; } = "";

    public bool IsLoaded => FilePath is not null;

    public void Open(string xmlPath)
    {
        Fields = XmlFieldLoader.Load(xmlPath);
        FilePath = xmlPath;
        LastResults = null;
        LastQuery = "";
    }

    public IReadOnlyList<Lesson> Search(SearchMethod method, SearchCriteria criteria)
    {
        if (FilePath is null) throw new InvalidOperationException("Спочатку відкрийте XML-файл");
        _context.Strategy = SearchStrategyFactory.Create(method);
        LastQuery = _context.DescribeQuery(criteria);
        LastResults = _context.Search(FilePath, criteria);
        return LastResults;
    }

    public void ClearResults()
    {
        LastResults = null;
        LastQuery = "";
    }

    public void SaveHtml(string xslText, Stream output)
    {
        if (FilePath is null) throw new InvalidOperationException("Спочатку відкрийте XML-файл");
        var xml = LastResults is not null
            ? HtmlTransformer.ToScheduleDocument(LastResults)
            : XDocument.Load(FilePath);
        HtmlTransformer.Transform(xml, xslText, output);
    }
}
