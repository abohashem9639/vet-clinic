using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.Dtos;

/// <summary>Uzmanlık alanı ekleme/düzenleme formu (MVC ve ileride REST API ortak kullanır).</summary>
public class SpecialtyInput
{
    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Uzmanlık adı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Uzmanlık adı")]
    public string Name { get; set; } = string.Empty;
}

/// <summary>Listede gösterilen uzmanlık satırı: ad ve bu alanda çalışan hekim sayısı.</summary>
public record SpecialtyRow(int Id, string Name, int VeterinarianCount);
