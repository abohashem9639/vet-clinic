using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Models.ViewModels;

/// <summary>
/// Randevu alma sayfası adım adım ilerler: hayvan → hizmet → hekim → gün → saat.
/// Seçimler adres çubuğunda (GET) taşınır; sayfa JavaScript olmadan da çalışır.
/// </summary>
public class BookingViewModel
{
    public int? EditId { get; init; }
    public List<PetRow> Pets { get; init; } = [];
    public List<Service> Services { get; init; } = [];
    public List<BookableVet> Vets { get; init; } = [];

    public int? PetId { get; init; }
    public int? ServiceId { get; init; }
    public int? VetId { get; init; }
    public DateOnly? Date { get; init; }

    public Service? Service { get; init; }
    public BookableVet? Vet { get; init; }
    /// <summary>Gün seçimi için önümüzdeki iki hafta.</summary>
    public List<DateOnly> Days { get; init; } = [];
    public List<DateTime> Slots { get; init; } = [];

    public BookingInput Input { get; init; } = new();
}
