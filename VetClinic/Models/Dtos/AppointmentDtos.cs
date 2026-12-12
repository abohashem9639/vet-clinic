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

/// <summary>Hekim panelindeki randevu satırı.</summary>
public record VisitRow(
    int Id,
    DateTime Start,
    DateTime End,
    string PetName,
    Species Species,
    string OwnerName,
    string ServiceName,
    AppointmentStatus Status,
    string? OwnerNote);

/// <summary>Hekim panelindeki sekmeler.</summary>
public enum VisitFilter { Pending, Today, Upcoming, Past }

/// <summary>Randevu reddi girdisi.</summary>
public class RejectInput
{
    [Required(ErrorMessage = "Ret nedeni zorunludur; üye bu metni görür.")]
    [StringLength(500, MinimumLength = 3, ErrorMessage = "Ret nedeni {2}-{1} karakter olmalıdır.")]
    [Display(Name = "Ret nedeni")]
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Muayene notu girdisi.</summary>
public class ExaminationInput
{
    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "Muayene notu {2}-{1} karakter olmalıdır.")]
    [Display(Name = "Muayene notu")]
    public string Note { get; set; } = string.Empty;
}
