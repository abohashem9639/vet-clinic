using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

/// <summary>
/// Hekim uzmanlık alanları (cerrahi, dermatoloji...) ile ilgili iş kuralları.
/// </summary>
public interface ISpecialtyManager
{
    Task<List<SpecialtyRow>> GetAllAsync();
    Task<Specialty?> GetByIdAsync(int id);
    Task<OperationResult<int>> CreateAsync(SpecialtyInput input);
    Task<OperationResult> UpdateAsync(int id, SpecialtyInput input);
    Task<OperationResult> DeleteAsync(int id);
}

public class SpecialtyManager(ApplicationDbContext db) : ISpecialtyManager
{
    public Task<List<SpecialtyRow>> GetAllAsync() =>
        db.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SpecialtyRow(s.Id, s.Name, s.Veterinarians.Count))
            .ToListAsync();

    public Task<Specialty?> GetByIdAsync(int id) =>
        db.Specialties
            .AsNoTracking()
            .Include(s => s.Veterinarians).ThenInclude(v => v.User)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<OperationResult<int>> CreateAsync(SpecialtyInput input)
    {
        var name = input.Name.Trim();
        if (await NameExistsAsync(name, exceptId: null))
            return OperationResult<int>.Fail($"\"{name}\" adlı bir uzmanlık zaten var.");

        var specialty = new Specialty { Name = name };
        db.Specialties.Add(specialty);
        await db.SaveChangesAsync();
        return OperationResult<int>.Ok(specialty.Id);
    }

    public async Task<OperationResult> UpdateAsync(int id, SpecialtyInput input)
    {
        var specialty = await db.Specialties.FindAsync(id);
        if (specialty is null)
            return OperationResult.Missing("Uzmanlık bulunamadı.");

        var name = input.Name.Trim();
        if (await NameExistsAsync(name, exceptId: id))
            return OperationResult.Fail($"\"{name}\" adlı bir uzmanlık zaten var.");

        specialty.Name = name;
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var specialty = await db.Specialties
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (specialty is null)
            return OperationResult.Missing("Uzmanlık bulunamadı.");

        // Hekime atanmış bir uzmanlık silinirse hekim profilleri sessizce değişir; önce hekimlerden kaldırılmalı.
        if (specialty.Veterinarians.Count > 0)
            return OperationResult.Fail(
                $"Bu uzmanlık {specialty.Veterinarians.Count} hekime atanmış olduğu için silinemez. Önce hekim profillerinden kaldırın.");

        db.Specialties.Remove(specialty);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private Task<bool> NameExistsAsync(string name, int? exceptId)
    {
        var lowered = name.ToLower();
        return db.Specialties.AnyAsync(s => s.Name.ToLower() == lowered && s.Id != exceptId);
    }
}
