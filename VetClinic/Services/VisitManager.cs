using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

/// <summary>
/// Randevunun klinik tarafı: onay, ret ve muayene notu. Hekim yalnızca kendi randevularını görür
/// (veterinarianId ile süzülür, başkasınınki 404). veterinarianId null ise işlem yönetici adınadır.
/// Durum akışı: Bekliyor → Onaylandı → Tamamlandı, ya da Bekliyor → Reddedildi.
/// </summary>
public interface IVisitManager
{
    /// <summary>Oturumdaki kullanıcının hekim profili; hekim değilse null.</summary>
    Task<int?> GetVeterinarianIdAsync(string userId);
    Task<List<VisitRow>> ListAsync(int? veterinarianId, VisitFilter filter, DateTime? now = null);
    Task<Dictionary<VisitFilter, int>> CountAsync(int? veterinarianId, DateTime? now = null);
    Task<Appointment?> FindAsync(int id, int? veterinarianId);
    Task<OperationResult> ApproveAsync(int id, int? veterinarianId, DateTime? now = null);
    Task<OperationResult> RejectAsync(int id, int? veterinarianId, RejectInput input);
    Task<OperationResult> CompleteAsync(int id, int? veterinarianId, ExaminationInput input, DateTime? now = null);
}

public class VisitManager(ApplicationDbContext db) : IVisitManager
{
    private const string Missing = "Randevu bulunamadı.";

    public async Task<int?> GetVeterinarianIdAsync(string userId) =>
        await db.Veterinarians.Where(v => v.UserId == userId).Select(v => (int?)v.Id).FirstOrDefaultAsync();

    public async Task<List<VisitRow>> ListAsync(int? veterinarianId, VisitFilter filter, DateTime? now = null)
    {
        var query = Filter(Scope(veterinarianId), filter, now ?? DateTime.Now);
        query = filter == VisitFilter.Past
            ? query.OrderByDescending(a => a.StartTime)
            : query.OrderBy(a => a.StartTime);

        var rows = await query
            .Take(200)
            .Select(a => new
            {
                a.Id, a.StartTime, a.DurationMinutes, Pet = a.Pet.Name, a.Pet.Species,
                Owner = a.Pet.Owner.FirstName + " " + a.Pet.Owner.LastName,
                Service = a.Service.Name, a.Status, a.OwnerNote
            })
            .ToListAsync();

        return rows.Select(a => new VisitRow(a.Id, a.StartTime, a.StartTime.AddMinutes(a.DurationMinutes),
            a.Pet, a.Species, a.Owner, a.Service, a.Status, a.OwnerNote)).ToList();
    }

    public async Task<Dictionary<VisitFilter, int>> CountAsync(int? veterinarianId, DateTime? now = null)
    {
        var at = now ?? DateTime.Now;
        var counts = new Dictionary<VisitFilter, int>();
        foreach (var f in Enum.GetValues<VisitFilter>())
            counts[f] = await Filter(Scope(veterinarianId), f, at).CountAsync();
        return counts;
    }

    public Task<Appointment?> FindAsync(int id, int? veterinarianId) =>
        Scope(veterinarianId)
            .Include(a => a.Pet).ThenInclude(p => p.Owner)
            .Include(a => a.Pet).ThenInclude(p => p.Vaccinations.OrderByDescending(v => v.DateGiven))
            .Include(a => a.Service)
            .Include(a => a.Veterinarian).ThenInclude(v => v.User)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<OperationResult> ApproveAsync(int id, int? veterinarianId, DateTime? now = null)
    {
        var a = await Tracked(id, veterinarianId);
        if (a is null)
            return OperationResult.Missing(Missing);
        if (a.Status != AppointmentStatus.Pending)
            return OperationResult.Fail("Yalnızca bekleyen randevular onaylanabilir.");
        if (a.StartTime <= (now ?? DateTime.Now))
            return OperationResult.Fail("Saati geçmiş bir talep onaylanamaz; reddedip üyeye yeni saat almasını söyleyin.");

        a.Status = AppointmentStatus.Approved;
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> RejectAsync(int id, int? veterinarianId, RejectInput input)
    {
        var a = await Tracked(id, veterinarianId);
        if (a is null)
            return OperationResult.Missing(Missing);
        if (a.Status != AppointmentStatus.Pending)
            return OperationResult.Fail("Yalnızca bekleyen randevular reddedilebilir.");

        a.Status = AppointmentStatus.Rejected; // saat yeniden boşa çıkar
        a.RejectionReason = input.Reason.Trim();
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> CompleteAsync(int id, int? veterinarianId, ExaminationInput input, DateTime? now = null)
    {
        var a = await Tracked(id, veterinarianId);
        if (a is null)
            return OperationResult.Missing(Missing);

        // Tamamlanmış randevunun notu düzeltilebilir; onaylı randevu ancak saati gelince tamamlanır.
        if (a.Status == AppointmentStatus.Approved)
        {
            if (a.StartTime > (now ?? DateTime.Now))
                return OperationResult.Fail("Randevu saati gelmeden muayene notu girilemez.");
            a.Status = AppointmentStatus.Completed;
        }
        else if (a.Status != AppointmentStatus.Completed)
        {
            return OperationResult.Fail("Muayene notu yalnızca onaylı ya da tamamlanmış randevuya girilir.");
        }

        a.ExaminationNote = input.Note.Trim();
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    // ---------- yardımcılar ----------

    private IQueryable<Appointment> Scope(int? veterinarianId) =>
        veterinarianId is { } v ? db.Appointments.AsNoTracking().Where(a => a.VeterinarianId == v) : db.Appointments.AsNoTracking();

    private Task<Appointment?> Tracked(int id, int? veterinarianId) =>
        db.Appointments.FirstOrDefaultAsync(a => a.Id == id && (veterinarianId == null || a.VeterinarianId == veterinarianId));

    private static IQueryable<Appointment> Filter(IQueryable<Appointment> q, VisitFilter filter, DateTime now)
    {
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        return filter switch
        {
            VisitFilter.Pending => q.Where(a => a.Status == AppointmentStatus.Pending),
            VisitFilter.Today => q.Where(a => a.StartTime >= today && a.StartTime < tomorrow
                                              && (a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed)),
            VisitFilter.Upcoming => q.Where(a => a.StartTime >= tomorrow && a.Status == AppointmentStatus.Approved),
            // Geçmiş: sonuçlanmış ya da saati geçmiş (bugün hariç) her şey
            _ => q.Where(a => a.Status == AppointmentStatus.Rejected || a.Status == AppointmentStatus.Cancelled
                              || (a.Status == AppointmentStatus.Completed && a.StartTime < today)
                              || (a.Status == AppointmentStatus.Approved && a.StartTime < today))
        };
    }
}
