using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.Entities;

public enum Species
{
    [Display(Name = "Köpek")] Dog = 1,
    [Display(Name = "Kedi")] Cat = 2,
    [Display(Name = "Kuş")] Bird = 3,
    [Display(Name = "Tavşan")] Rabbit = 4,
    [Display(Name = "Kemirgen")] Rodent = 5,
    [Display(Name = "Sürüngen")] Reptile = 6,
    [Display(Name = "Diğer")] Other = 99
}

/// <summary>
/// Evcil hayvan. Her hayvan bir üyeye (sahibine) aittir.
/// </summary>
public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    public Species Species { get; set; }

    [StringLength(50)]
    public string? Breed { get; set; }

    public DateOnly BirthDate { get; set; }

    [Range(0.01, 1000)]
    public decimal WeightKg { get; set; }

    [StringLength(260)]
    public string? PhotoPath { get; set; } // Eski şemayla uyumluluk için korunur.
    public PetPhoto? Photo { get; set; }

    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

public class PetPhoto
{
    [Key]
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;
    public byte[] Content { get; set; } = [];
}

/// <summary>
/// Aşı kaydı: aşı adı, yapıldığı tarih ve bir sonraki doz tarihi.
/// </summary>
public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    [Required, StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly DateGiven { get; set; }

    public DateOnly? NextDoseDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
