using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Models.ViewModels;

/// <summary>Ana sayfa: yayındaki hizmetler ve kliniğin anlık durumu.</summary>
public record HomeViewModel(IReadOnlyList<Service> Services, ClinicSnapshot Clinic);
