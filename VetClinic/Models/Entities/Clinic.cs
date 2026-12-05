using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.Entities;

/// <summary>
/// Klinik bilgileri. Proje tek klinik üzerinde çalışır (ödevde kabul edilir).
/// </summary>
public class Clinic
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    public ICollection<ClinicWorkingHour> WorkingHours { get; set; } = new List<ClinicWorkingHour>();
}

/// <summary>
/// Kliniğin haftalık çalışma saatleri (her gün için bir satır).
/// </summary>
public class ClinicWorkingHour
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }

    public bool IsClosed { get; set; }

    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
}
