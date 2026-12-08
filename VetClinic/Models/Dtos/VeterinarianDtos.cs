using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.Dtos;

/// <summary>
/// Hekim ekleme/düzenleme formu. Hekim hem bir giriş hesabı (ad, e-posta, şifre)
/// hem de bir profil (unvan, uzmanlıklar, verdiği hizmetler) demektir; ikisi tek formda alınır.
/// </summary>
public class VeterinarianInput
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Eklerken zorunlu; düzenlerken boş bırakılırsa şifre değişmez.</summary>
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Password { get; set; }

    [StringLength(50, ErrorMessage = "Unvan en fazla 50 karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Title { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Biyografi")]
    public string? Biography { get; set; }

    [Display(Name = "Aktif (randevu alabilir)")]
    public bool IsActive { get; set; } = true;

    public List<int> SpecialtyIds { get; set; } = new();
    public List<int> ServiceIds { get; set; } = new();
}

/// <summary>Hekim listesindeki bir satır.</summary>
public record VeterinarianRow(
    int Id,
    string FullName,
    string? Title,
    string Email,
    IReadOnlyList<string> Specialties,
    int ServiceCount,
    bool IsActive);
