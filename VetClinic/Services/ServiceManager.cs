using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

/// <summary>
/// Klinik hizmetleri (muayene, aşı, kısırlaştırma...) ile ilgili tüm iş kuralları.
/// </summary>
public interface IServiceManager
{
    Task<List<Service>> GetAllAsync(bool includeInactive = true);
    Task<Service?> GetByIdAsync(int id);
    Task<int> CountAppointmentsAsync(int serviceId);
    Task<OperationResult<int>> CreateAsync(ServiceInput input);
    Task<OperationResult> UpdateAsync(int id, ServiceInput input);
    Task<OperationResult> DeleteAsync(int id);
}

public class ServiceManager(ApplicationDbContext db) : IServiceManager
{
    public Task<List<Service>> GetAllAsync(bool includeInactive = true) =>
        db.Services
            .AsNoTracking()
            .Where(s => includeInactive || s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();

    public Task<Service?> GetByIdAsync(int id) =>
        db.Services
            .AsNoTracking()
            .Include(s => s.Veterinarians).ThenInclude(v => v.User)
            .FirstOrDefaultAsync(s => s.Id == id);

    public Task<int> CountAppointmentsAsync(int serviceId) =>
        db.Appointments.CountAsync(a => a.ServiceId == serviceId);

    public async Task<OperationResult<int>> CreateAsync(ServiceInput input)
    {
        var name = input.Name.Trim();
        if (await NameExistsAsync(name, exceptId: null))
            return OperationResult<int>.Fail($"\"{name}\" adlı bir hizmet zaten var.");

        var service = new Service();
        Apply(service, input);
        db.Services.Add(service);
        await db.SaveChangesAsync();

        return OperationResult<int>.Ok(service.Id);
    }

    public async Task<OperationResult> UpdateAsync(int id, ServiceInput input)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null)
            return OperationResult.Missing("Hizmet bulunamadı.");

        var name = input.Name.Trim();
        if (await NameExistsAsync(name, exceptId: id))
            return OperationResult.Fail($"\"{name}\" adlı bir hizmet zaten var.");

        // Not: Fiyat/süre değişikliği eski randevuları etkilemez; randevu kendi kopyasını saklar.
        Apply(service, input);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null)
            return OperationResult.Missing("Hizmet bulunamadı.");

        // Randevu geçmişi olan hizmet silinirse raporlar bozulur; bunun yerine pasif yapılmalıdır.
        var appointmentCount = await CountAppointmentsAsync(id);
        if (appointmentCount > 0)
            return OperationResult.Fail(
                $"Bu hizmete ait {appointmentCount} randevu olduğu için silinemez. Hizmeti pasif yapabilirsiniz.");

        db.Services.Remove(service);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private Task<bool> NameExistsAsync(string name, int? exceptId)
    {
        var lowered = name.ToLower();
        return db.Services.AnyAsync(s => s.Name.ToLower() == lowered && s.Id != exceptId);
    }

    private static void Apply(Service service, ServiceInput input)
    {
        service.Name = input.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        service.DurationMinutes = input.DurationMinutes!.Value;
        service.Price = input.Price!.Value;
        service.IsActive = input.IsActive;
    }
}
