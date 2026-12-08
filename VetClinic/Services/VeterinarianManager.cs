using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

/// <summary>
/// Veteriner hekim iş kuralları. Bir hekim = Identity kullanıcısı (Veteriner rolü) + Veterinarian profili.
/// İkisi aynı veritabanı işleminde (transaction) oluşturulur; biri başarısız olursa hiçbiri kaydedilmez.
/// </summary>
public interface IVeterinarianManager
{
    Task<List<VeterinarianRow>> GetAllAsync();
    Task<Veterinarian?> GetByIdAsync(int id);
    Task<int> CountAppointmentsAsync(int veterinarianId);
    Task<OperationResult<int>> CreateAsync(VeterinarianInput input);
    Task<OperationResult> UpdateAsync(int id, VeterinarianInput input);
    Task<OperationResult> DeleteAsync(int id);
}

public class VeterinarianManager(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : IVeterinarianManager
{
    public async Task<List<VeterinarianRow>> GetAllAsync()
    {
        var vets = await db.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .OrderByDescending(v => v.IsActive)
            .ThenBy(v => v.User.FirstName).ThenBy(v => v.User.LastName)
            .ToListAsync();

        return vets.Select(v => new VeterinarianRow(
                v.Id,
                v.User.FullName,
                v.Title,
                v.User.Email ?? "",
                v.Specialties.Select(s => s.Name).OrderBy(n => n).ToList(),
                v.Services.Count,
                v.IsActive))
            .ToList();
    }

    public Task<Veterinarian?> GetByIdAsync(int id) =>
        db.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);

    public Task<int> CountAppointmentsAsync(int veterinarianId) =>
        db.Appointments.CountAsync(a => a.VeterinarianId == veterinarianId);

    public async Task<OperationResult<int>> CreateAsync(VeterinarianInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Password))
            return OperationResult<int>.Fail("Yeni hekim için şifre zorunludur.");

        await using var tx = await db.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            FirstName = input.FirstName.Trim(),
            LastName = input.LastName.Trim(),
            Email = input.Email.Trim(),
            UserName = input.Email.Trim(),
            PhoneNumber = Clean(input.Phone),
            EmailConfirmed = true
        };

        var created = await userManager.CreateAsync(user, input.Password);
        if (!created.Succeeded)
            return OperationResult<int>.Fail(Describe(created));

        var role = await userManager.AddToRoleAsync(user, Roles.Veterinarian);
        if (!role.Succeeded)
            return OperationResult<int>.Fail(Describe(role));

        var vet = new Veterinarian { UserId = user.Id };
        ApplyProfile(vet, input);
        await ApplyRelationsAsync(vet, input);
        db.Veterinarians.Add(vet);
        await db.SaveChangesAsync();

        await tx.CommitAsync();
        return OperationResult<int>.Ok(vet.Id);
    }

    public async Task<OperationResult> UpdateAsync(int id, VeterinarianInput input)
    {
        var vet = await db.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
            return OperationResult.Missing("Hekim bulunamadı.");

        await using var tx = await db.Database.BeginTransactionAsync();
        var user = vet.User;

        // E-posta aynı zamanda kullanıcı adıdır; değişirse ikisi birlikte güncellenir.
        var email = input.Email.Trim();
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var byEmail = await userManager.FindByEmailAsync(email);
            if (byEmail is not null && byEmail.Id != user.Id)
                return OperationResult.Fail("Bu e-posta adresi başka bir hesapta kayıtlı.");
            user.Email = email;
            user.UserName = email;
        }

        user.FirstName = input.FirstName.Trim();
        user.LastName = input.LastName.Trim();
        user.PhoneNumber = Clean(input.Phone);

        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded)
            return OperationResult.Fail(Describe(updated));

        if (!string.IsNullOrWhiteSpace(input.Password))
        {
            // Yönetici eski şifreyi bilmez: şifre kaldırılıp yenisi atanır.
            await userManager.RemovePasswordAsync(user);
            var pw = await userManager.AddPasswordAsync(user, input.Password);
            if (!pw.Succeeded)
                return OperationResult.Fail(Describe(pw));
        }

        ApplyProfile(vet, input);
        vet.Specialties.Clear();
        vet.Services.Clear();
        await ApplyRelationsAsync(vet, input);
        await db.SaveChangesAsync();

        await tx.CommitAsync();
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id)
    {
        var vet = await db.Veterinarians.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
            return OperationResult.Missing("Hekim bulunamadı.");

        // Randevu geçmişi olan hekim silinirse eski randevular sahipsiz kalır; pasif yapılmalıdır.
        var count = await CountAppointmentsAsync(id);
        if (count > 0)
            return OperationResult.Fail(
                $"Bu hekime ait {count} randevu olduğu için silinemez. Hekimi pasif yapabilirsiniz.");

        // Kullanıcı silinince profil de silinir (cascade).
        var result = await userManager.DeleteAsync(vet.User);
        return result.Succeeded ? OperationResult.Ok() : OperationResult.Fail(Describe(result));
    }

    private static void ApplyProfile(Veterinarian vet, VeterinarianInput input)
    {
        vet.Title = Clean(input.Title);
        vet.Phone = Clean(input.Phone);
        vet.Biography = Clean(input.Biography);
        vet.IsActive = input.IsActive;
    }

    /// <summary>Formdan gelen kimliklerden yalnızca veritabanında gerçekten var olanlar bağlanır.</summary>
    private async Task ApplyRelationsAsync(Veterinarian vet, VeterinarianInput input)
    {
        var specialtyIds = input.SpecialtyIds.Distinct().ToList();
        var serviceIds = input.ServiceIds.Distinct().ToList();

        foreach (var s in await db.Specialties.Where(s => specialtyIds.Contains(s.Id)).ToListAsync())
            vet.Specialties.Add(s);
        foreach (var s in await db.Services.Where(s => serviceIds.Contains(s.Id)).ToListAsync())
            vet.Services.Add(s);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Identity hatalarını Türkçe tek cümleye çevirir.</summary>
    private static string Describe(IdentityResult result) =>
        result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail")
            ? "Bu e-posta adresi başka bir hesapta kayıtlı."
            : string.Join(" ", result.Errors.Select(e => e.Description));
}
