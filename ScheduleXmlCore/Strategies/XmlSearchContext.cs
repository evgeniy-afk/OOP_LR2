using ScheduleXmlCore.Models;

namespace ScheduleXmlCore.Strategies;

public sealed class XmlSearchContext
{
    public IXmlSearchStrategy Strategy { get; set; }

    public XmlSearchContext(IXmlSearchStrategy strategy) => Strategy = strategy;

    public IReadOnlyList<Lesson> Search(string xmlPath, SearchCriteria criteria) =>
        Strategy.Search(xmlPath, criteria);

    public string DescribeQuery(SearchCriteria criteria) => Strategy.DescribeQuery(criteria);
}
