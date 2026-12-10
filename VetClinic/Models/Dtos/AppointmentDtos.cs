using System.ComponentModel.DataAnnotations;
using VetClinic.Models.Entities;

namespace VetClinic.Models.Dtos;

/// <summary>Üyenin randevu talebi (MVC formu, REST API ve MCP aracı ortak).</summary>
public class BookingInput
{
    [Required(ErrorMessage = "Hayvan seçin.")]
    [Display(Name = "Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Hekim seçin.")]
    [Display(Name = "Hekim")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    [Display(Name = "Saat")]
    public DateTime? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Hekime not")]
    public string? OwnerNote { get; set; }
}

/// <summary>Randevu listesindeki bir satır.</summary>
public record AppointmentRow(
    int Id,
    DateTime Start,
    DateTime End,
    string PetName,
    string ServiceName,
    string VetName,
    decimal Price,
    AppointmentStatus Status,
    string? OwnerNote,
    string? RejectionReason,
    string? ExaminationNote,
    bool CanCancel);

/// <summary>Bir hizmeti verebilen ve çalışma planı olan hekim.</summary>
public record BookableVet(int Id, string Name, IReadOnlySet<DayOfWeek> WorkDays);
