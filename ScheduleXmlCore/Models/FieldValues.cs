namespace ScheduleXmlCore.Models;

public sealed record FieldValues(string Name, bool IsAttribute, IReadOnlyList<string> Values)
{
    public string DisplayName => ScheduleSchema.DisplayName(Name);
}
