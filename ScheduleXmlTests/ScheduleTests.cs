using System.Text;
using System.Xml.Linq;
using ScheduleXmlCore.Models;
using ScheduleXmlCore.Services;
using ScheduleXmlCore.Strategies;
using Xunit;

namespace ScheduleXmlTests;

public class StrategyTests
{
    private static readonly string XmlPath = Path.Combine(AppContext.BaseDirectory, "Data", "Schedule.xml");

    private static SearchCriteria Criteria(string keyword = "", params (string Name, bool Attr, string Value)[] filters)
    {
        var c = new SearchCriteria { Keyword = keyword };
        foreach (var f in filters) c.Filters.Add(new SearchFilter(f.Name, f.Attr, f.Value));
        return c;
    }

    public static IEnumerable<object[]> Cases()
    {
        yield return new object[] { Criteria(), 11 };
        yield return new object[] { Criteria("", ("Day", true, "Понеділок")), 2 };
        yield return new object[] { Criteria("", ("Group", false, "К-18")), 5 };
        yield return new object[] { Criteria("", ("Group", false, "К-18"), ("Type", false, "Лекція")), 2 };
        yield return new object[] { Criteria("", ("Subject", false, "Комп'ютерні мережі")), 2 };
        yield return new object[] { Criteria("", ("Building", true, "2")), 3 };
        yield return new object[] { Criteria("", ("Plan", false, "48 год, залік")), 2 };
        yield return new object[] { Criteria("коваленко"), 2 };
        yield return new object[] { Criteria("ПРАКТИКА", ("Faculty", true, "Механіко-математичний")), 1 };
        yield return new object[] { Criteria("", ("Day", true, "Неділя")), 0 };
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void AllThreeStrategiesGiveSameResult(SearchCriteria criteria, int expected)
    {
        var sax = new SaxSearchStrategy().Search(XmlPath, criteria);
        var dom = new DomSearchStrategy().Search(XmlPath, criteria);
        var linq = new LinqSearchStrategy().Search(XmlPath, criteria);

        Assert.Equal(expected, sax.Count);
        Assert.Equal(expected, dom.Count);
        Assert.Equal(expected, linq.Count);

        var s = sax.Select(l => l.ToString()).ToList();
        Assert.Equal(s, dom.Select(l => l.ToString()).ToList());
        Assert.Equal(s, linq.Select(l => l.ToString()).ToList());
    }

    [Fact]
    public void FactoryCreatesRightStrategy()
    {
        Assert.IsType<SaxSearchStrategy>(SearchStrategyFactory.Create(SearchMethod.Sax));
        Assert.IsType<DomSearchStrategy>(SearchStrategyFactory.Create(SearchMethod.Dom));
        Assert.IsType<LinqSearchStrategy>(SearchStrategyFactory.Create(SearchMethod.Linq));
    }

    [Fact]
    public void ContextDelegatesToCurrentStrategy()
    {
        var context = new XmlSearchContext(new SaxSearchStrategy());
        var c = Criteria("", ("Day", true, "Середа"));
        Assert.Equal(2, context.Search(XmlPath, c).Count);
        context.Strategy = new DomSearchStrategy();
        Assert.Equal(2, context.Search(XmlPath, c).Count);
    }

    [Fact]
    public void XPathIsGeneratedDynamically()
    {
        var c = Criteria("", ("Day", true, "Понеділок"), ("Group", false, "К-18"));
        Assert.Equal("/Schedule/Lesson[@Day='Понеділок' and Group='К-18']", DomSearchStrategy.BuildXPath(c));
        Assert.Equal("/Schedule/Lesson", DomSearchStrategy.BuildXPath(new SearchCriteria()));
    }

    [Theory]
    [InlineData("abc", "'abc'")]
    [InlineData("Комп'ютерні", "\"Комп'ютерні\"")]
    [InlineData("a'b\"c", "concat('a', \"'\", 'b\"c')")]
    public void XPathLiteralEscapesQuotes(string value, string expected) =>
        Assert.Equal(expected, DomSearchStrategy.XPathLiteral(value));
}

public class LoaderAndHtmlTests
{
    private static readonly string XmlPath = Path.Combine(AppContext.BaseDirectory, "Data", "Schedule.xml");
    private static readonly string XslPath = Path.Combine(AppContext.BaseDirectory, "Data", "Schedule.xsl");

    [Fact]
    public void LoaderFindsFieldsAndDistinctValues()
    {
        var fields = XmlFieldLoader.Load(XmlPath);
        var day = fields.Single(f => f.Name == "Day");
        Assert.True(day.IsAttribute);
        Assert.Equal("День", day.DisplayName);
        Assert.Equal(6, day.Values.Count);

        var teacher = fields.Single(f => f.Name == "Teacher");
        Assert.False(teacher.IsAttribute);
        Assert.Equal(7, teacher.Values.Count);
    }

    [Fact]
    public void FileMeetsRequirements()
    {
        var doc = XDocument.Load(XmlPath);
        var counts = doc.Root!.Elements("Lesson").Select(l => l.Attributes().Count()).Distinct().ToList();
        Assert.True(counts.Count > 1);
        Assert.True(doc.Root.Elements("Lesson").Elements().Any());
    }

    [Fact]
    public void BadFileGivesClearError()
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, "<Wrong><x/></Wrong>");
        Assert.Throws<InvalidDataException>(() => XmlFieldLoader.Load(path));
        File.WriteAllText(path, "not xml");
        Assert.Throws<InvalidDataException>(() => XmlFieldLoader.Load(path));
    }

    [Fact]
    public void WholeFileTransformsToHtml()
    {
        var service = new ScheduleService();
        service.Open(XmlPath);
        using var ms = new MemoryStream();
        service.SaveHtml(File.ReadAllText(XslPath), ms);
        string html = Encoding.UTF8.GetString(ms.ToArray());

        Assert.Contains("<table", html);
        Assert.Contains("Об'єктно-орієнтоване програмування", html);
        Assert.Equal(12, CountRows(html));
    }

    [Fact]
    public void SearchResultsTransformToHtml()
    {
        var service = new ScheduleService();
        service.Open(XmlPath);
        var c = new SearchCriteria();
        c.Filters.Add(new SearchFilter("Day", true, "Вівторок"));
        service.Search(SearchMethod.Dom, c);
        Assert.Contains("XPath", service.LastQuery);

        using var ms = new MemoryStream();
        service.SaveHtml(File.ReadAllText(XslPath), ms);
        string html = Encoding.UTF8.GetString(ms.ToArray());
        Assert.Equal(3, CountRows(html));
        Assert.Contains("Теорія формальних мов", html);
    }

    [Fact]
    public void ClearResetsResults()
    {
        var service = new ScheduleService();
        service.Open(XmlPath);
        service.Search(SearchMethod.Sax, new SearchCriteria());
        service.ClearResults();
        Assert.Null(service.LastResults);
        Assert.Equal("", service.LastQuery);
    }

    private static int CountRows(string html) =>
        html.Split("<tr").Length - 1;
}
