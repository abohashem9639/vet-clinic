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
    int TodayAppointmentCount);

/// <summary>
/// Admin paneli istatistikleri ve raporlar (LINQ sorguları).
/// </summary>
public interface IReportManager
{
    Task<DashboardStats> GetDashboardStatsAsync();
}

public class ReportManager(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : IReportManager
{
    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var members = await userManager.GetUsersInRoleAsync(Roles.Member);

        return new DashboardStats(
            MemberCount: members.Count,
            VeterinarianCount: await db.Veterinarians.CountAsync(v => v.IsActive),
            PetCount: await db.Pets.CountAsync(),
            ActiveServiceCount: await db.Services.CountAsync(s => s.IsActive),
            PendingAppointmentCount: await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
            TodayAppointmentCount: await db.Appointments.CountAsync(a =>
                a.StartTime >= today && a.StartTime < tomorrow &&
                (a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Pending)));
    }
}
