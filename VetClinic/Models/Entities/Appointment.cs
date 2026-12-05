using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.Entities;

public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")] Pending = 0,
    [Display(Name = "Onaylandı")] Approved = 1,
    [Display(Name = "Reddedildi")] Rejected = 2,
    [Display(Name = "Tamamlandı")] Completed = 3,
    [Display(Name = "İptal Edildi")] Cancelled = 4
}

/// <summary>
/// Randevu. "Bekliyor" durumunda oluşur; Admin veya ilgili veteriner onaylar/reddeder.
/// Süre ve ücret, randevu anındaki hizmet bilgisinden kopyalanır (hizmet fiyatı sonradan değişse de randevu etkilenmez).
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public DateTime StartTime { get; set; }

    // Kayıt anındaki hizmet süresi ve ücreti
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }

    public DateTime EndTime => StartTime.AddMinutes(DurationMinutes);

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500)]
    public string? OwnerNote { get; set; } // Sahibin randevu alırken yazdığı not

    [StringLength(500)]
    public string? RejectionReason { get; set; }

    [StringLength(2000)]
    public string? ExaminationNote { get; set; } // Tamamlanan randevu için hekimin muayene notu

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
