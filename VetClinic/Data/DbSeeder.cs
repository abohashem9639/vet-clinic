using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Models.Entities;

namespace VetClinic.Data;

/// <summary>
/// Uygulama açılırken veritabanını günceller (migration) ve başlangıç verilerini ekler.
/// Her adım "yoksa ekle" mantığıyla çalışır; tekrar çalıştırmak güvenlidir.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        await SeedRolesAsync(provider.GetRequiredService<RoleManager<IdentityRole>>());
        await SeedAdminAsync(
            provider.GetRequiredService<UserManager<ApplicationUser>>(),
            provider.GetRequiredService<IConfiguration>());
        await SeedClinicAsync(db);
        await SeedSpecialtiesAsync(db);
        await SeedServicesAsync(db);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager, IConfiguration config)
    {
        var email = config["SeedAdmin:Email"]!;
        var password = config["SeedAdmin:Password"]!;

        if (await userManager.FindByEmailAsync(email) is not null)
            return;

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = "Sistem",
            LastName = "Yöneticisi"
        };

        var result = await userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                "Admin oluşturulamadı: " + string.Join(", ", result.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(admin, Roles.Admin);
    }

    private static async Task SeedClinicAsync(ApplicationDbContext db)
    {
        if (await db.Clinics.AnyAsync())
            return;

        var clinic = new Clinic
        {
            Name = "PatiCare Veteriner Kliniği",
            Address = "Serdivan, Sakarya",
            Phone = "0264 000 00 00"
        };

        // Hafta içi 09:00-18:00, Cumartesi 10:00-15:00, Pazar kapalı
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            clinic.WorkingHours.Add(day switch
            {
                DayOfWeek.Sunday => new ClinicWorkingHour { DayOfWeek = day, IsClosed = true },
                DayOfWeek.Saturday => new ClinicWorkingHour { DayOfWeek = day, OpenTime = new(10, 0), CloseTime = new(15, 0) },
                _ => new ClinicWorkingHour { DayOfWeek = day, OpenTime = new(9, 0), CloseTime = new(18, 0) }
            });
        }

        db.Clinics.Add(clinic);
        await db.SaveChangesAsync();
    }

    private static async Task SeedSpecialtiesAsync(ApplicationDbContext db)
    {
        if (await db.Specialties.AnyAsync())
            return;

        string[] names = ["Küçük Hayvan", "Egzotik Hayvan", "Cerrahi", "Dermatoloji", "Diş Sağlığı", "İç Hastalıkları"];
        db.Specialties.AddRange(names.Select(n => new Specialty { Name = n }));
        await db.SaveChangesAsync();
    }

    private static async Task SeedServicesAsync(ApplicationDbContext db)
    {
        if (await db.Services.AnyAsync())
            return;

        db.Services.AddRange(
            new Service { Name = "Genel Muayene", DurationMinutes = 30, Price = 750, Description = "Genel sağlık kontrolü" },
            new Service { Name = "Aşı Uygulaması", DurationMinutes = 15, Price = 500, Description = "Karma, kuduz, iç-dış parazit vb." },
            new Service { Name = "Kısırlaştırma", DurationMinutes = 120, Price = 6000, Description = "Cerrahi kısırlaştırma operasyonu" },
            new Service { Name = "Diş Temizliği", DurationMinutes = 60, Price = 2500, Description = "Diş taşı temizliği" },
            new Service { Name = "Tıraş ve Bakım", DurationMinutes = 45, Price = 900, Description = "Yıkama, tıraş, tırnak kesimi" });
        await db.SaveChangesAsync();
    }
}
