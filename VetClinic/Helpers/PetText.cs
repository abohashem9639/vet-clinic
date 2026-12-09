using System.ComponentModel.DataAnnotations;
using System.Reflection;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Helpers;

/// <summary>Hayvan bilgilerinin Türkçe gösterimi: tür adı, yaş, kilo, doz durumu.</summary>
public static class PetText
{
    public const int SoonDays = 30;

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public static string ToTr(this Species species) =>
        typeof(Species).GetField(species.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? species.ToString();

    /// <summary>"3 yaş", "7 aylık" veya "2 haftalık".</summary>
    public static string Age(DateOnly birth, DateOnly? today = null)
    {
        var t = today ?? Today;
        var months = (t.Year - birth.Year) * 12 + t.Month - birth.Month - (t.Day < birth.Day ? 1 : 0);
        if (months >= 12) return $"{months / 12} yaş";
        if (months >= 1) return $"{months} aylık";
        var weeks = Math.Max(0, (t.DayNumber - birth.DayNumber) / 7);
        return weeks == 0 ? "yeni doğan" : $"{weeks} haftalık";
    }

    public static string Kg(decimal kg) => $"{kg:0.##} kg";

    public static DoseStatus Status(DateOnly? next, DateOnly? today = null)
    {
        if (next is null) return DoseStatus.None;
        var t = today ?? Today;
        if (next.Value < t) return DoseStatus.Overdue;
        return next.Value.DayNumber - t.DayNumber <= SoonDays ? DoseStatus.Soon : DoseStatus.Later;
    }

    public static string Date(DateOnly d) => d.ToString("d MMMM yyyy");
}
