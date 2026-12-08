namespace ScheduleXmlCore.Models;

public static class ScheduleSchema
{
    public const string RootElement = "Schedule";
    public const string ItemElement = "Lesson";

    private static readonly Dictionary<string, string> DisplayNames = new()
    {
        ["Faculty"] = "Факультет",
        ["Department"] = "Кафедра",
        ["Day"] = "День",
        ["Time"] = "Час",
        ["Room"] = "Аудиторія",
        ["Building"] = "Корпус",
        ["Subject"] = "Дисципліна",
        ["Teacher"] = "Викладач",
        ["Group"] = "Група",
        ["Type"] = "Вид заняття",
        ["Students"] = "Студентів",
        ["Plan"] = "Навчальний план",
    };

    public static string DisplayName(string name) =>
        DisplayNames.TryGetValue(name, out var display) ? display : name;
}
