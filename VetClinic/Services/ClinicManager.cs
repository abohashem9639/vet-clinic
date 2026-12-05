using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Services;

/// <summary>Bir günün çalışma saatleri (haftalık şerit ve "şu an açık mı" bilgisi için).</summary>
public record DayHours(DayOfWeek Day, string Name, string ShortName, bool IsClosed, TimeOnly Open, TimeOnly Close, bool IsToday)
{
    public string Text => IsClosed ? "Kapalı" : $"{Open:HH\\:mm}–{Close:HH\\:mm}";
}

/// <summary>Kliniğin özet bilgisi: adres, telefon, Pazartesi'den başlayan haftalık saatler ve anlık durum.</summary>
public record ClinicSnapshot(
    string Name,
    string? Address,
    string? Phone,
    IReadOnlyList<DayHours> Week,
    bool IsOpenNow,
    string StatusText,
    string TodayText);

public interface IClinicManager
{
    Task<ClinicSnapshot> GetSnapshotAsync(DateTime? now = null);
}

public class ClinicManager(ApplicationDbContext db) : IClinicManager
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<ClinicSnapshot> GetSnapshotAsync(DateTime? now = null)
    {
        var at = now ?? DateTime.Now;
        var clinic = await db.Clinics.AsNoTracking()
            .Include(c => c.WorkingHours)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        // Pazartesi → Pazar sırası (Türkiye'de hafta Pazartesi başlar)
        var week = Enumerable.Range(0, 7)
            .Select(i => (DayOfWeek)((i + 1) % 7))
            .Select(day =>
            {
                var h = clinic?.WorkingHours.FirstOrDefault(w => w.DayOfWeek == day);
                return new DayHours(
                    day,
                    Tr.DateTimeFormat.GetDayName(day),
                    Tr.DateTimeFormat.GetAbbreviatedDayName(day),
                    h is null || h.IsClosed,
                    h?.OpenTime ?? default,
                    h?.CloseTime ?? default,
                    day == at.DayOfWeek);
            })
            .ToList();

        var today = week.First(d => d.IsToday);
        var time = TimeOnly.FromDateTime(at);
        var isOpen = !today.IsClosed && time >= today.Open && time < today.Close;

        string status;
        if (isOpen)
            status = $"Açık · kapanış {today.Close:HH\\:mm}";
        else if (!today.IsClosed && time < today.Open)
            status = $"Kapalı · açılış {today.Open:HH\\:mm}";
        else
        {
            var next = Enumerable.Range(1, 7)
                .Select(i => week.First(d => d.Day == (DayOfWeek)(((int)at.DayOfWeek + i) % 7)))
                .FirstOrDefault(d => !d.IsClosed);
            status = next is null
                ? "Kapalı"
                : $"Kapalı · açılış {(next.Day == at.AddDays(1).DayOfWeek ? "yarın" : next.Name)} {next.Open:HH\\:mm}";
        }

        return new ClinicSnapshot(
            clinic?.Name ?? "PatiCare Veteriner Kliniği",
            clinic?.Address,
            clinic?.Phone,
            week,
            isOpen,
            status,
            at.ToString("d MMMM dddd", Tr));
    }
}
