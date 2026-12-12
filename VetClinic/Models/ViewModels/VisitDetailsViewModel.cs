using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;

namespace VetClinic.Models.ViewModels;

/// <summary>Hekimin randevu sayfası: randevu, hayvanın aşı geçmişi ve durumuna göre ret/muayene formları.</summary>
public record VisitDetailsViewModel(Appointment Appointment, RejectInput Reject, ExaminationInput Exam, DateTime Now);
