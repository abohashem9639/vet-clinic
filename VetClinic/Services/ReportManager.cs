using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models.Entities;

namespace VetClinic.Services;

public record DashboardStats(
    int MemberCount,
    int VeterinarianCount,
    int PetCount,
    int ActiveServiceCount,
    int PendingAppointmentCount,
    int TodayAppointmentCount,
    int VaccinesDueThisWeekCount);

/// <summary>Onay bekleyen bir randevunun panelde gösterilen satırı.</summary>
public record PendingAppointmentRow(
    int Id,
    DateTime StartTime,
    string PetName,
    string OwnerName,
    string ServiceName,
    string VeterinarianName);

/// <summary>Yönetim paneli ana ekranında gösterilen her şey.</summary>
public record AdminDashboard(
    DashboardStats Stats,
    IReadOnlyList<PendingAppointmentRow> Pending,
    IReadOnlyList<Service> Services,
    ClinicSnapshot Clinic);

/// <summary>
/// Admin paneli istatistikleri ve raporlar (LINQ sorguları).
/// </summary>
public interface IReportManager
{
    Task<DashboardStats> GetDashboardStatsAsync();
    Task<AdminDashboard> GetAdminDashboardAsync();
}

public class ReportManager(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    IClinicManager clinic) : IReportManager
{
    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var todayDate = DateOnly.FromDateTime(today);
        var weekEnd = todayDate.AddDays(7);

        var members = await userManager.GetUsersInRoleAsync(Roles.Member);

        return new DashboardStats(
            MemberCount: members.Count,
            VeterinarianCount: await db.Veterinarians.CountAsync(v => v.IsActive),
            PetCount: await db.Pets.CountAsync(),
            ActiveServiceCount: await db.Services.CountAsync(s => s.IsActive),
            PendingAppointmentCount: await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
            TodayAppointmentCount: await db.Appointments.CountAsync(a =>
                a.StartTime >= today && a.StartTime < tomorrow &&
                (a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Pending)),
            VaccinesDueThisWeekCount: await db.VaccinationRecords.CountAsync(v =>
                v.NextDoseDate != null && v.NextDoseDate >= todayDate && v.NextDoseDate < weekEnd));
    }

    public async Task<AdminDashboard> GetAdminDashboardAsync()
    {
        var pending = await db.Appointments.AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Pending)
            .OrderBy(a => a.StartTime)
            .Take(8)
            .Select(a => new PendingAppointmentRow(
                a.Id,
                a.StartTime,
                a.Pet.Name,
                a.Pet.Owner.FirstName + " " + a.Pet.Owner.LastName,
                a.Service.Name,
                a.Veterinarian.User.FirstName + " " + a.Veterinarian.User.LastName))
            .ToListAsync();

        var services = await db.Services.AsNoTracking()
            .OrderByDescending(s => s.IsActive).ThenBy(s => s.Name)
            .ToListAsync();

        return new AdminDashboard(
            await GetDashboardStatsAsync(),
            pending,
            services,
            await clinic.GetSnapshotAsync());
    }
}
