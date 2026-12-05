using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.Entities;

/// <summary>
/// Kliniğin sunduğu hizmet (muayene, aşı, kısırlaştırma...). Süre, randevu çakışma hesabında kullanılır.
/// </summary>
public class Service
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(5, 480)]
    public int DurationMinutes { get; set; }

    [Range(0, 1_000_000)]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    // Bu hizmeti verebilen hekimler (çoka-çok)
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
