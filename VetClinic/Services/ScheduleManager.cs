using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

/// <summary>
/// Hekimlerin haftalık çalışma saatleri. Kural: her gün en fazla bir vardiya, kliniğin açık olduğu
/// saatlerin içinde, 15 dakikalık adımlarla ve en az 30 dakika. Randevu saatleri bu plana göre üretilir.
/// </summary>
public interface IScheduleManager
{
    /// <summary>Pazartesi'den Pazar'a 7 gün; hekim yoksa null.</summary>
    Task<List<ScheduleDay>?> GetWeekAsync(int veterinarianId);
    Task<OperationResult> SaveWeekAsync(int veterinarianId, ScheduleInput input);
}

public class ScheduleManager(ApplicationDbContext db, IClinicManager clinic) : IScheduleManager
{
    public const int StepMinutes = 15;
    public const int MinShiftMinutes = 30;

    public async Task<List<ScheduleDay>?> GetWeekAsync(int veterinarianId)
    {
        if (!await db.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
            return null;

        var shifts = await db.VetAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

        var week = (await clinic.GetSnapshotAsync()).Week;
        return week.Select(d =>
        {
            var s = shifts.Where(a => a.DayOfWeek == d.Day).OrderBy(a => a.StartTime).FirstOrDefault();
            return new ScheduleDay(d.Day, d.Name, d.IsClosed, d.Open, d.Close,
                s is not null, s?.StartTime ?? default, s?.EndTime ?? default);
        }).ToList();
    }

    public async Task<OperationResult> SaveWeekAsync(int veterinarianId, ScheduleInput input)
    {
        if (!await db.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
            return OperationResult.Missing("Hekim bulunamadı.");

        var week = (await clinic.GetSnapshotAsync()).Week;
        var errors = new List<string>();
        var shifts = new List<VetAvailability>();

        foreach (var day in input.Days.Where(d => d.Works).DistinctBy(d => d.Day))
        {
            var c = week.FirstOrDefault(w => w.Day == day.Day);
            if (c is null)
                continue;

            if (c.IsClosed)
            {
                errors.Add($"{c.Name}: klinik kapalı, çalışma saati girilemez.");
                continue;
            }
            if (day.Start is not { } start || day.End is not { } end)
            {
                errors.Add($"{c.Name}: başlangıç ve bitiş saatini girin.");
                continue;
            }

            if (!OnStep(start) || !OnStep(end))
                errors.Add($"{c.Name}: saatler {StepMinutes} dakikalık adımlarla seçilmeli (09:00, 09:15...).");
            else if (end <= start)
                errors.Add($"{c.Name}: bitiş saati başlangıçtan sonra olmalı.");
            else if ((end - start).TotalMinutes < MinShiftMinutes)
                errors.Add($"{c.Name}: vardiya en az {MinShiftMinutes} dakika olmalı.");
            else if (start < c.Open || end > c.Close)
                errors.Add($"{c.Name}: klinik saatlerinin ({c.Text}) dışına çıkılamaz.");
            else
                shifts.Add(new VetAvailability { VeterinarianId = veterinarianId, DayOfWeek = day.Day, StartTime = start, EndTime = end });
        }

        if (errors.Count > 0)
            return OperationResult.Fail(string.Join(" ", errors));

        // Eski plan silinip yenisi yazılır; ikisi tek işlemde yapılır.
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.VetAvailabilities.Where(a => a.VeterinarianId == veterinarianId).ExecuteDeleteAsync();
        db.VetAvailabilities.AddRange(shifts);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OperationResult.Ok();
    }

    private static bool OnStep(TimeOnly t) => t.Second == 0 && t.Millisecond == 0 && t.Minute % StepMinutes == 0;
}
