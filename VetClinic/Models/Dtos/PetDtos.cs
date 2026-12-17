using System.ComponentModel.DataAnnotations;
using VetClinic.Models.Entities;

namespace VetClinic.Models.Dtos;

/// <summary>Evcil hayvan ekleme/güncelleme girdisi (üye formu ve REST API ortak).</summary>
public class PetInput
{
    public IFormFile? Photo { get; set; }
    public bool RemovePhoto { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçin.")]
    [Display(Name = "Tür")]
    public Species? Species { get; set; }

    [StringLength(50, ErrorMessage = "Irk en fazla {1} karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 1000, ErrorMessage = "Kilo {1} ile {2} kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }
}

/// <summary>Aşı kaydı girdisi.</summary>
public class VaccinationInput
{
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı tarih")]
    public DateOnly? DateGiven { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki doz")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Not")]
    public string? Notes { get; set; }
}

/// <summary>Üyenin hayvan listesindeki bir satır.</summary>
public record PetRow(int Id, string Name, Species Species, string? Breed, DateOnly BirthDate, decimal WeightKg, int VaccineCount, DateOnly? NextDose, bool HasPhoto);

/// <summary>Sonraki aşı dozunun durumu.</summary>
public enum DoseStatus { None, Later, Soon, Overdue }
