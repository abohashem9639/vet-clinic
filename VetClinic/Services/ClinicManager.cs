using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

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
    Task<OperationResult> SaveHoursAsync(ScheduleInput input);
}

public class ClinicManager(ApplicationDbContext db) : IClinicManager
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<OperationResult> SaveHoursAsync(ScheduleInput input)
    {
        if (input.Days.Count != 7 || input.Days.Any(d => !Enum.IsDefined(d.Day)) ||
            input.Days.DistinctBy(d => d.Day).Count() != 7)
            return OperationResult.Fail("Haftanın her günü bir kez belirtilmelidir.");

        await using var tx = await db.Database.BeginTransactionAsync();
        var clinic = await db.Clinics.Include(c => c.WorkingHours).OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (clinic is null) return OperationResult.Missing("Klinik bulunamadı.");
        var shifts = await db.VetAvailabilities.AsNoTracking()
            .Select(s => new { s.DayOfWeek, s.StartTime, s.EndTime, s.Veterinarian.User.FirstName, s.Veterinarian.User.LastName })
            .ToListAsync();
        var now = DateTime.Now;
        var visits = await db.Appointments.AsNoTracking()
            .Where(a => a.StartTime >= now.Date &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .Select(a => new { a.StartTime, a.DurationMinutes }).ToListAsync();

        foreach (var day in input.Days)
        {
            var name = Tr.DateTimeFormat.GetDayName(day.Day);
            var hours = clinic.WorkingHours.SingleOrDefault(h => h.DayOfWeek == day.Day);
            if (hours is null) return OperationResult.Fail($"{name} kaydı bulunamadı.");
            var start = day.Start ?? hours.OpenTime;
            var end = day.End ?? hours.CloseTime;
            if (day.Works && (day.Start is null || day.End is null || end <= start ||
                !ScheduleManager.OnStep(start) || !ScheduleManager.OnStep(end) ||
                (end - start).TotalMinutes < ScheduleManager.MinShiftMinutes))
                return OperationResult.Fail($"{name} için saatleri 15 dakikalık aralıklarla seçin. Klinik en az 30 dakika açık kalmalıdır.");

            if (hours.IsClosed == !day.Works && (!day.Works || (hours.OpenTime == start && hours.CloseTime == end)))
                continue;

            var conflict = shifts.FirstOrDefault(s => s.DayOfWeek == day.Day &&
                (!day.Works || s.StartTime < start || s.EndTime > end));
            if (conflict is not null)
                return OperationResult.Fail($"{name} günü önce {conflict.FirstName} {conflict.LastName} için tanımlanan {conflict.StartTime:HH:mm}–{conflict.EndTime:HH:mm} vardiyasını düzenleyin.");

            var visit = visits.FirstOrDefault(a => a.StartTime.DayOfWeek == day.Day &&
                a.StartTime.AddMinutes(a.DurationMinutes) > now &&
                (!day.Works || a.StartTime.TimeOfDay < start.ToTimeSpan() ||
                 a.StartTime.TimeOfDay.Add(TimeSpan.FromMinutes(a.DurationMinutes)) > end.ToTimeSpan()));
            if (visit is not null)
                return OperationResult.Fail($"{visit.StartTime:dd.MM.yyyy HH:mm} tarihli randevu yeni çalışma saatlerinin dışında kalıyor.");

            hours.IsClosed = !day.Works;
            if (day.Works)
            {
                hours.OpenTime = start;
                hours.CloseTime = end;
            }
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OperationResult.Ok();
    }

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
