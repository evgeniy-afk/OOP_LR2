namespace ScheduleXmlCore.Strategies;

public enum SearchMethod { Sax, Dom, Linq }

public static class SearchStrategyFactory
{
    public static IXmlSearchStrategy Create(SearchMethod method) => method switch
    {
        SearchMethod.Sax => new SaxSearchStrategy(),
        SearchMethod.Dom => new DomSearchStrategy(),
        SearchMethod.Linq => new LinqSearchStrategy(),
        _ => throw new ArgumentOutOfRangeException(nameof(method)),
    };
}
