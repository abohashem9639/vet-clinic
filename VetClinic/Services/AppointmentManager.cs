using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

/// <summary>
/// Randevu iş kuralları. Uygun saatler hekimin haftalık planından, hizmetin süresinden ve hekimin
/// mevcut randevularından hesaplanır; çakışan saat hiç önerilmez ve kayıt anında yeniden denetlenir.
/// Üye tarafındaki her işlem hayvanın sahibine göre süzülür (IDOR koruması).
/// </summary>
public interface IAppointmentManager
{
    Task<List<AppointmentRow>> ListForOwnerAsync(string ownerId, DateTime? now = null, int? appointmentId = null);
    Task<List<BookableVet>> GetBookableVetsAsync(int serviceId);
    Task<List<DateTime>> GetSlotsAsync(int veterinarianId, int serviceId, DateOnly date, DateTime? now = null, int? excludingId = null);
    Task<OperationResult<int>> BookAsync(string ownerId, BookingInput input, DateTime? now = null);
    Task<Appointment?> FindOwnedAsync(int id, string ownerId);
    Task<OperationResult<int>> UpdateAsync(int id, string ownerId, BookingInput input);
    Task<OperationResult> DeleteAsync(int id, string ownerId);
    Task<OperationResult> CancelAsync(int id, string ownerId, DateTime? now = null);
}

public class AppointmentManager(ApplicationDbContext db) : IAppointmentManager
{
    /// <summary>Saat adımları (09:00, 09:15...).</summary>
    public const int StepMinutes = 15;
    /// <summary>En fazla kaç gün sonrasına randevu alınabilir.</summary>
    public const int BookingWindowDays = 60;

    /// <summary>Hekimin zamanını tutan durumlar; reddedilen ve iptal edilen randevular saati boşaltır.</summary>
    private static readonly AppointmentStatus[] Blocking = [AppointmentStatus.Pending, AppointmentStatus.Approved];

    public async Task<List<AppointmentRow>> ListForOwnerAsync(string ownerId, DateTime? now = null, int? appointmentId = null)
    {
        var at = now ?? DateTime.Now;
        var rows = await db.Appointments
            .AsNoTracking()
            .Where(a => a.Pet.OwnerId == ownerId)
            .Where(a => appointmentId == null || a.Id == appointmentId)
            .OrderByDescending(a => a.StartTime)
            .Select(a => new
            {
                a.Id, a.StartTime, a.DurationMinutes, Pet = a.Pet.Name, Service = a.Service.Name,
                Vet = (a.Veterinarian.Title == null ? "" : a.Veterinarian.Title + " ") + a.Veterinarian.User.FirstName + " " + a.Veterinarian.User.LastName,
                a.Price, a.Status, a.OwnerNote, a.RejectionReason, a.ExaminationNote
            })
            .ToListAsync();

        return rows.Select(a => new AppointmentRow(
                a.Id, a.StartTime, a.StartTime.AddMinutes(a.DurationMinutes), a.Pet, a.Service, a.Vet, a.Price, a.Status,
                a.OwnerNote, a.RejectionReason, a.ExaminationNote,
                CanCancel: Blocking.Contains(a.Status) && a.StartTime > at))
            .ToList();
    }

    public async Task<List<BookableVet>> GetBookableVetsAsync(int serviceId)
    {
        var vets = await db.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive && v.Services.Any(s => s.Id == serviceId && s.IsActive) && v.Availabilities.Any())
            .Select(v => new
            {
                v.Id,
                Name = (v.Title == null ? "" : v.Title + " ") + v.User.FirstName + " " + v.User.LastName,
                Days = v.Availabilities.Select(a => a.DayOfWeek).ToList()
            })
            .OrderBy(v => v.Name)
            .ToListAsync();

        return vets.Select(v => new BookableVet(v.Id, v.Name, v.Days.ToHashSet())).ToList();
    }

    public async Task<List<DateTime>> GetSlotsAsync(int veterinarianId, int serviceId, DateOnly date, DateTime? now = null, int? excludingId = null)
    {
        var at = now ?? DateTime.Now;
        var today = DateOnly.FromDateTime(at);
        if (date < today || date > today.AddDays(BookingWindowDays))
            return [];

        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        var vetOk = await db.Veterinarians.AnyAsync(v =>
            v.Id == veterinarianId && v.IsActive && v.Services.Any(s => s.Id == serviceId));
        if (service is null || !vetOk)
            return [];

        var shifts = await db.VetAvailabilities.AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId && a.DayOfWeek == date.DayOfWeek)
            .ToListAsync();
        if (shifts.Count == 0)
            return [];

        // O günün dolu aralıkları (bekleyen + onaylı randevular)
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var busy = await db.Appointments.AsNoTracking()
            .Where(a => a.Id != excludingId && a.VeterinarianId == veterinarianId && Blocking.Contains(a.Status)
                        && a.StartTime >= dayStart && a.StartTime < dayEnd)
            .Select(a => new { a.StartTime, a.DurationMinutes })
            .ToListAsync();

        var length = TimeSpan.FromMinutes(service.DurationMinutes);
        var slots = new List<DateTime>();
        foreach (var shift in shifts.OrderBy(s => s.StartTime))
        {
            var end = date.ToDateTime(shift.EndTime);
            for (var start = date.ToDateTime(shift.StartTime); start + length <= end; start = start.AddMinutes(StepMinutes))
            {
                if (start <= at)
                    continue;
                var overlaps = busy.Any(b => b.StartTime < start + length && b.StartTime.AddMinutes(b.DurationMinutes) > start);
                if (!overlaps)
                    slots.Add(start);
            }
        }
        return slots;
    }

    public Task<Appointment?> FindOwnedAsync(int id, string ownerId) =>
        db.Appointments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id && a.Pet.OwnerId == ownerId);

    public Task<OperationResult<int>> BookAsync(string ownerId, BookingInput input, DateTime? now = null) =>
        SaveAsync(null, ownerId, input, now);

    public Task<OperationResult<int>> UpdateAsync(int id, string ownerId, BookingInput input) =>
        SaveAsync(id, ownerId, input, null);

    private async Task<OperationResult<int>> SaveAsync(int? id, string ownerId, BookingInput input, DateTime? now)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var at = now ?? DateTime.Now;
        var appointment = new Appointment();
        if (id.HasValue)
        {
            var current = await db.Appointments.SingleOrDefaultAsync(a => a.Id == id && a.Pet.OwnerId == ownerId);
            if (current is null)
                return OperationResult<int>.Missing("Randevu bulunamadı.");
            if (!Blocking.Contains(current.Status) || current.StartTime <= at)
                return OperationResult<int>.Fail("Yalnızca başlamamış ve aktif randevular düzenlenebilir.");
            appointment = current;
        }

        var pet = await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == input.PetId && p.OwnerId == ownerId);
        if (pet is null)
            return OperationResult<int>.Missing("Hayvan bulunamadı.");

        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == input.ServiceId && s.IsActive);
        if (service is null)
            return OperationResult<int>.Fail("Bu hizmet şu an randevuya açık değil.");

        var start = input.StartTime!.Value;

        // Kontrol ile kayıt aynı işlemde: iki kişi aynı saati aynı anda alamaz.
        var slots = await GetSlotsAsync(input.VeterinarianId!.Value, service.Id, DateOnly.FromDateTime(start), at, id);
        if (!slots.Contains(start))
            return OperationResult<int>.Fail("Seçtiğiniz saat artık uygun değil. Lütfen listeden başka bir saat seçin.");

        var end = start.AddMinutes(service.DurationMinutes);
        var petBusy = await db.Appointments.AsNoTracking()
            .Where(a => a.Id != id && a.PetId == pet.Id && Blocking.Contains(a.Status)
                        && a.StartTime >= start.Date && a.StartTime < start.Date.AddDays(1))
            .Select(a => new { a.StartTime, a.DurationMinutes })
            .ToListAsync();
        if (petBusy.Any(b => b.StartTime < end && b.StartTime.AddMinutes(b.DurationMinutes) > start))
            return OperationResult<int>.Fail($"{pet.Name} için bu saatlerde başka bir randevu var.");

        appointment.PetId = pet.Id;
        appointment.VeterinarianId = input.VeterinarianId.Value;
        appointment.ServiceId = service.Id;
        appointment.StartTime = start;
        appointment.DurationMinutes = service.DurationMinutes;
        appointment.Price = service.Price;
        appointment.OwnerNote = string.IsNullOrWhiteSpace(input.OwnerNote) ? null : input.OwnerNote.Trim();
        appointment.Status = AppointmentStatus.Pending;
        if (id is null)
            db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OperationResult<int>.Ok(appointment.Id);
    }

    public async Task<OperationResult> DeleteAsync(int id, string ownerId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var appointment = await db.Appointments.SingleOrDefaultAsync(a => a.Id == id && a.Pet.OwnerId == ownerId);
        if (appointment is null)
            return OperationResult.Missing("Randevu bulunamadı.");
        if (appointment.Status is not (AppointmentStatus.Cancelled or AppointmentStatus.Rejected)
            || appointment.ExaminationNote is not null)
            return OperationResult.Fail("Yalnızca iptal edilen veya reddedilen talepler silinebilir.");

        db.Appointments.Remove(appointment);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> CancelAsync(int id, string ownerId, DateTime? now = null)
    {
        var at = now ?? DateTime.Now;
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id && a.Pet.OwnerId == ownerId);
        if (appointment is null)
            return OperationResult.Missing("Randevu bulunamadı.");

        if (!Blocking.Contains(appointment.Status))
            return OperationResult.Fail("Bu randevu zaten sonuçlanmış; iptal edilemez.");
        if (appointment.StartTime <= at)
            return OperationResult.Fail("Başlamış ya da geçmiş bir randevu iptal edilemez.");

        appointment.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }
}
