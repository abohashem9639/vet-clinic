using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.Entities;

/// <summary>
/// Veteriner hekim profili. Giriş yapabilmesi için bir ApplicationUser hesabına bağlıdır.
/// </summary>
public class Veterinarian
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [StringLength(50)]
    public string? Title { get; set; } // Örn: "Vet. Hek.", "Dr."

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(1000)]
    public string? Biography { get; set; }

    public bool IsActive { get; set; } = true;

    // Uzmanlık alanları (çoka-çok)
    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();

    // Verebildiği hizmetler (çoka-çok)
    public ICollection<Service> Services { get; set; } = new List<Service>();

    // Haftalık müsaitlik saatleri
    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

/// <summary>
/// Uzmanlık alanı (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...).
/// </summary>
public class Specialty
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}

/// <summary>
/// Hekimin belirli bir gündeki müsait olduğu zaman aralığı. Randevular yalnızca bu aralıklara alınabilir.
/// </summary>
public class VetAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}
