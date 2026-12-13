using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;
using VetClinic.Models.ViewModels;
using VetClinic.Services;

namespace VetClinic.Controllers;

/// <summary>
/// Üyenin randevuları: randevu alma, listeleme ve iptal. Sahip kimliği oturumdan alınır;
/// başka üyenin hayvanı ya da randevusu için yapılan istekler 404 döner.
/// </summary>
[Authorize(Roles = Roles.Member)]
public class AppointmentsController(
    IAppointmentManager appointments,
    IPetManager pets,
    IServiceManager services,
    UserManager<ApplicationUser> users) : Controller
{
    private const int DaysShown = 14;
    private string OwnerId => users.GetUserId(User)!;

    public async Task<IActionResult> Index() => View(await appointments.ListForOwnerAsync(OwnerId));

    [HttpGet]
    public async Task<IActionResult> Book(int? petId, int? serviceId, int? vetId, DateOnly? date)
    {
        var model = await BuildAsync(petId, serviceId, vetId, date, new BookingInput());
        return Request.Headers["X-Requested-With"] == "XMLHttpRequest"
            ? PartialView("_BookingSteps", model)
            : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(BookingInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await appointments.BookAsync(OwnerId, input);
            if (result.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Randevu talebiniz alındı. Hekim onayladığında durumu \"Onaylandı\" olarak görünür.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        var date = input.StartTime is { } s ? DateOnly.FromDateTime(s) : (DateOnly?)null;
        return View(await BuildAsync(input.PetId, input.ServiceId, input.VeterinarianId, date, input));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await appointments.CancelAsync(id, OwnerId);
        if (result.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Randevu iptal edildi; saat başka üyelere açıldı.";
        else
            TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Seçimlere göre bir sonraki adımın seçeneklerini hazırlar. Geçersiz seçimler sessizce düşürülür.</summary>
    private async Task<BookingViewModel> BuildAsync(int? petId, int? serviceId, int? vetId, DateOnly? date, BookingInput input)
    {
        var myPets = await pets.ListAsync(OwnerId);
        var active = (await services.GetAllAsync()).Where(s => s.IsActive).OrderBy(s => s.Name).ToList();

        if (myPets.All(p => p.Id != petId)) petId = myPets.Count == 1 ? myPets[0].Id : null;
        var service = active.FirstOrDefault(s => s.Id == serviceId);

        var vets = service is null ? [] : await appointments.GetBookableVetsAsync(service.Id);
        var vet = vets.FirstOrDefault(v => v.Id == vetId) ?? (vets.Count == 1 ? vets[0] : null);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var days = Enumerable.Range(0, DaysShown).Select(today.AddDays).ToList();
        var slots = new List<DateTime>();
        if (vet is not null && service is not null)
        {
            if (date is null || date < today || date > today.AddDays(AppointmentManager.BookingWindowDays))
                date = days.FirstOrDefault(d => vet.WorkDays.Contains(d.DayOfWeek));
            if (date is { } d && date != default)
                slots = await appointments.GetSlotsAsync(vet.Id, service.Id, d);
        }
        else
        {
            date = null;
        }

        return new BookingViewModel
        {
            Pets = myPets,
            Services = active,
            Vets = vets,
            PetId = petId,
            ServiceId = service?.Id,
            VetId = vet?.Id,
            Date = date == default ? null : date,
            Service = service,
            Vet = vet,
            Days = days,
            Slots = slots,
            Input = input
        };
    }
}
