using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models.Dtos;

/// <summary>
/// Hizmet ekleme/güncelleme girdisi. Hem MVC formunda hem REST API isteğinde aynı doğrulama kuralları kullanılır.
/// </summary>
public class ServiceInput
{
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı {2}-{1} karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int? DurationMinutes { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ücret {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal? Price { get; set; }

    [Display(Name = "Aktif (randevuya açık)")]
    public bool IsActive { get; set; } = true;
}

/// <summary>Hizmetin dışarıya (API/MCP) verilen hali — entity yerine bu döndürülür.</summary>
public record ServiceDto(int Id, string Name, string? Description, int DurationMinutes, decimal Price, bool IsActive);
