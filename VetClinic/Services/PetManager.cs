using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Helpers;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

/// <summary>
/// Evcil hayvan ve aşı kayıtları. IDOR koruması bu katmandadır: her sorgu sahibin kimliğiyle (ownerId)
/// süzülür. Başka bir üyenin kaydı "bulunamadı" sayılır; böylece kaydın var olup olmadığı da sızmaz.
/// MVC, REST API ve MCP araçları bu sınıfı aynı şekilde kullanır.
/// </summary>
public interface IPetManager
{
    Task<List<PetRow>> ListAsync(string ownerId);
    Task<byte[]?> GetPhotoAsync(int id, string ownerId);
    Task<Pet?> FindAsync(int id, string ownerId);
    Task<OperationResult<int>> CreateAsync(string ownerId, PetInput input);
    Task<OperationResult> UpdateAsync(int id, string ownerId, PetInput input);
    Task<OperationResult> DeleteAsync(int id, string ownerId);

    Task<VaccinationRecord?> FindVaccinationAsync(int id, string ownerId);
    Task<OperationResult<int>> AddVaccinationAsync(int petId, string ownerId, VaccinationInput input);
    Task<OperationResult> UpdateVaccinationAsync(int id, string ownerId, VaccinationInput input);
    /// <summary>Başarılıysa kaydın ait olduğu hayvanın Id'sini döner.</summary>
    Task<OperationResult<int>> DeleteVaccinationAsync(int id, string ownerId);
}

public class PetManager(ApplicationDbContext db) : IPetManager
{
    private const string PetMissing = "Hayvan bulunamadı.";
    private const string VaccineMissing = "Aşı kaydı bulunamadı.";

    public async Task<List<PetRow>> ListAsync(string ownerId)
    {
        var rows = await db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id, p.Name, p.Species, p.Breed, p.BirthDate, p.WeightKg,
                HasPhoto = p.Photo != null,
                Count = p.Vaccinations.Count,
                Doses = p.Vaccinations.Where(v => v.NextDoseDate != null).Select(v => v.NextDoseDate).ToList()
            })
            .ToListAsync();

        // Listede gösterilen doz: kayıtlı sonraki doz tarihlerinin en erkeni
        return rows.Select(r => new PetRow(r.Id, r.Name, r.Species, r.Breed, r.BirthDate, r.WeightKg, r.Count,
                r.Doses.Min(), r.HasPhoto))
            .ToList();
    }

    public Task<byte[]?> GetPhotoAsync(int id, string ownerId) =>
        db.PetPhotos.Where(p => p.PetId == id && p.Pet.OwnerId == ownerId)
            .Select(p => p.Content).SingleOrDefaultAsync();

    public Task<Pet?> FindAsync(int id, string ownerId) =>
        db.Pets
            .AsNoTracking()
            .Include(p => p.Photo)
            .AsSplitQuery()
            .Include(p => p.Vaccinations.OrderByDescending(v => v.DateGiven))
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);

    public async Task<OperationResult<int>> CreateAsync(string ownerId, PetInput input)
    {
        var error = await CheckAsync(ownerId, input, exceptId: null);
        if (error is not null)
            return OperationResult<int>.Fail(error);

        var pet = new Pet { OwnerId = ownerId };
        var photoError = await ApplyPhotoAsync(pet, input);
        if (photoError is not null)
            return OperationResult<int>.Fail(photoError);
        Apply(pet, input);
        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        return OperationResult<int>.Ok(pet.Id);
    }

    public async Task<OperationResult> UpdateAsync(int id, string ownerId, PetInput input)
    {
        var pet = await db.Pets.Include(p => p.Photo).FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
            return OperationResult.Missing(PetMissing);

        var error = await CheckAsync(ownerId, input, exceptId: id);
        if (error is not null)
            return OperationResult.Fail(error);

        var photoError = await ApplyPhotoAsync(pet, input);
        if (photoError is not null)
            return OperationResult.Fail(photoError);
        Apply(pet, input);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    private static async Task<string?> ApplyPhotoAsync(Pet pet, PetInput input)
    {
        if (input.RemovePhoto && input.Photo is not null)
            return "Yeni fotoğraf seçerken kaldırma seçeneğini kapatın.";
        if (input.RemovePhoto)
            pet.Photo = null;
        if (input.Photo is null)
            return null;

        var result = await PetPhotoProcessor.ProcessAsync(input.Photo);
        if (!result.Succeeded)
            return result.Error;
        pet.Photo ??= new PetPhoto();
        pet.Photo.Content = result.Value!;
        return null;
    }

    public async Task<OperationResult> DeleteAsync(int id, string ownerId)
    {
        var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
        if (pet is null)
            return OperationResult.Missing(PetMissing);

        if (await db.Appointments.AnyAsync(a => a.PetId == id))
            return OperationResult.Fail($"{pet.Name} için randevu kaydı var; randevu geçmişi korunmak üzere silinemez.");

        db.Pets.Remove(pet); // aşı kayıtları da silinir (cascade)
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public Task<VaccinationRecord?> FindVaccinationAsync(int id, string ownerId) =>
        db.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id && v.Pet.OwnerId == ownerId);

    public async Task<OperationResult<int>> AddVaccinationAsync(int petId, string ownerId, VaccinationInput input)
    {
        if (!await db.Pets.AnyAsync(p => p.Id == petId && p.OwnerId == ownerId))
            return OperationResult<int>.Missing(PetMissing);

        var error = Check(input);
        if (error is not null)
            return OperationResult<int>.Fail(error);

        var record = new VaccinationRecord { PetId = petId };
        Apply(record, input);
        db.VaccinationRecords.Add(record);
        await db.SaveChangesAsync();
        return OperationResult<int>.Ok(record.Id);
    }

    public async Task<OperationResult> UpdateVaccinationAsync(int id, string ownerId, VaccinationInput input)
    {
        var record = await db.VaccinationRecords.FirstOrDefaultAsync(v => v.Id == id && v.Pet.OwnerId == ownerId);
        if (record is null)
            return OperationResult.Missing(VaccineMissing);

        var error = Check(input);
        if (error is not null)
            return OperationResult.Fail(error);

        Apply(record, input);
        await db.SaveChangesAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult<int>> DeleteVaccinationAsync(int id, string ownerId)
    {
        var record = await db.VaccinationRecords.FirstOrDefaultAsync(v => v.Id == id && v.Pet.OwnerId == ownerId);
        if (record is null)
            return OperationResult<int>.Missing(VaccineMissing);

        db.VaccinationRecords.Remove(record);
        await db.SaveChangesAsync();
        return OperationResult<int>.Ok(record.PetId);
    }

    // ---------- iş kuralları ----------

    private async Task<string?> CheckAsync(string ownerId, PetInput input, int? exceptId)
    {
        var today = PetText.Today;
        if (input.BirthDate > today)
            return "Doğum tarihi bugünden sonra olamaz.";
        if (input.BirthDate < today.AddYears(-60))
            return "Doğum tarihi 60 yıldan eski olamaz.";
        if (input.Species is { } s && !Enum.IsDefined(s))
            return "Geçerli bir tür seçin.";

        var name = input.Name.Trim();
        var taken = await db.Pets.AnyAsync(p => p.OwnerId == ownerId && p.Name == name && p.Id != exceptId);
        return taken ? $"\"{name}\" adında bir hayvanınız zaten kayıtlı." : null;
    }

    private static string? Check(VaccinationInput input)
    {
        if (input.DateGiven > PetText.Today)
            return "Aşının yapıldığı tarih bugünden sonra olamaz.";
        if (input.NextDoseDate is { } next && next <= input.DateGiven)
            return "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";
        return null;
    }

    private static void Apply(Pet pet, PetInput input)
    {
        pet.Name = input.Name.Trim();
        pet.Species = input.Species!.Value;
        pet.Breed = string.IsNullOrWhiteSpace(input.Breed) ? null : input.Breed.Trim();
        pet.BirthDate = input.BirthDate!.Value;
        pet.WeightKg = input.WeightKg!.Value;
    }

    private static void Apply(VaccinationRecord record, VaccinationInput input)
    {
        record.VaccineName = input.VaccineName.Trim();
        record.DateGiven = input.DateGiven!.Value;
        record.NextDoseDate = input.NextDoseDate;
        record.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
    }
}
