using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinic.Models.Entities;

/// <summary>
/// Sistemdeki her kullanıcı (Admin, Veteriner, Üye). IdentityUser'a ad/soyad eklenir.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string FullName => $"{FirstName} {LastName}";

    // Üye ise sahip olduğu evcil hayvanlar
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    // Veteriner ise bağlı hekim profili (yoksa null)
    public Veterinarian? VeterinarianProfile { get; set; }
}
