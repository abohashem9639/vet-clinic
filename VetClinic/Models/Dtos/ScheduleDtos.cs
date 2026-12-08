namespace VetClinic.Models.Dtos;

/// <summary>Haftalık çalışma saatleri formundaki bir günün satırı.</summary>
public class ScheduleDayInput
{
    public DayOfWeek Day { get; set; }
    public bool Works { get; set; }
    public TimeOnly? Start { get; set; }
    public TimeOnly? End { get; set; }
}

/// <summary>Bir hekimin haftalık çalışma planı (Pazartesi → Pazar, günde bir vardiya).</summary>
public class ScheduleInput
{
    public List<ScheduleDayInput> Days { get; set; } = [];
}

/// <summary>Hekimin bir günü, kliniğin o günkü saatleriyle birlikte.</summary>
public record ScheduleDay(
    DayOfWeek Day,
    string Name,
    bool ClinicClosed,
    TimeOnly ClinicOpen,
    TimeOnly ClinicClose,
    bool Works,
    TimeOnly Start,
    TimeOnly End)
{
    public string ClinicText => ClinicClosed ? "Klinik kapalı" : $"Klinik {ClinicOpen:HH':'mm}–{ClinicClose:HH':'mm}";
    public string Text => Works ? $"{Start:HH':'mm}–{End:HH':'mm}" : "Çalışmıyor";
    public double Hours => Works ? (End - Start).TotalHours : 0;
}
