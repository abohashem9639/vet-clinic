using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetClinic.Helpers;
using VetClinic.Services;

namespace VetClinic.Mcp;

[McpServerToolType]
public sealed class ClinicTools(IHttpContextAccessor http, IPetManager pets, IAppointmentManager appointments)
{
    private string OwnerId => http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new McpException("Üye oturumu bulunamadı.");

    [McpServerTool(Name = "list_my_pets", ReadOnly = true)]
    [Description("Üyenin hayvanlarını, aşı sayılarını ve sonraki doz tarihlerini listeler.")]
    public async Task<object> PetsAsync() =>
        (await pets.ListAsync(OwnerId)).Select(p => new {
            p.Id, p.Name, Species = p.Species.ToDisplayName(), p.Breed, p.BirthDate,
            p.WeightKg, p.VaccineCount, p.NextDose
        }).ToArray();

    [McpServerTool(Name = "list_my_appointments", ReadOnly = true)]
    [Description("Üyenin randevularını Türkiye saatiyle listeler. upcomingOnly yalnızca yaklaşan aktif randevuları gösterir.")]
    public async Task<object> AppointmentsAsync(bool upcomingOnly = false) =>
        (await appointments.ListForOwnerAsync(OwnerId))
            .Where(a => !upcomingOnly || a.CanCancel)
            .Select(a => new {
                a.Id, a.PetName, a.VetName, a.ServiceName, a.Start, a.End,
                a.Price, Status = a.Status.ToDisplayName(), a.CanCancel
            }).ToArray();

    [McpServerTool(Name = "cancel_my_appointment", Destructive = true)]
    [Description("Üyenin kendi randevusunu iptal eder. Hayvan ve saati kullanıcıya gösterip açık onay aldıktan sonra confirmed=true ile çağırın.")]
    public async Task<string> CancelAsync(int appointmentId, bool confirmed = false)
    {
        if (!confirmed) throw new McpException("İptal için açık onay gerekiyor.");
        var result = await appointments.CancelAsync(appointmentId, OwnerId);
        if (!result.Succeeded) throw new McpException(result.Error ?? "İptal başarısız.");
        return "Randevu iptal edildi.";
    }
}
