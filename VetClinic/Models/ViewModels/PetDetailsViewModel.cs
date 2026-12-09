using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Models.ViewModels;

/// <summary>Hayvan sayfası: bilgiler, aşı geçmişi ve yeni aşı formu.</summary>
public record PetDetailsViewModel(Pet Pet, VaccinationInput NewVaccine);
