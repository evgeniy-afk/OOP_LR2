using ScheduleXmlCore.Models;

namespace ScheduleXmlCore.Strategies;

public interface IXmlSearchStrategy
{
    string Name { get; }

    IReadOnlyList<Lesson> Search(string xmlPath, SearchCriteria criteria);

    string DescribeQuery(SearchCriteria criteria);
}
