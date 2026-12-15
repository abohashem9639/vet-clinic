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
    public Task<IActionResult> Book(BookingInput input) => SaveAsync(null, input);

    [HttpGet]
    public async Task<IActionResult> Edit(int id, int? petId, int? serviceId, int? vetId, DateOnly? date)
    {
        var current = await appointments.FindOwnedAsync(id, OwnerId);
        if (current is null)
            return NotFound();
        if (current.StartTime <= DateTime.Now ||
            current.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
        {
            TempData["Error"] = "Bu randevu artık düzenlenemez.";
            return RedirectToAction(nameof(Index));
        }

        if (!Request.Query.ContainsKey("serviceId"))
        {
            petId = current.PetId;
            serviceId = current.ServiceId;
            vetId = current.VeterinarianId;
            date = DateOnly.FromDateTime(current.StartTime);
        }
        var input = new BookingInput
        {
            OwnerNote = petId == current.PetId ? current.OwnerNote : null,
            StartTime = current.StartTime
        };
        var model = await BuildAsync(petId, serviceId, vetId, date, input, id);
        return Request.Headers["X-Requested-With"] == "XMLHttpRequest"
            ? PartialView("_BookingSteps", model)
            : View("Book", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(int id, BookingInput input) => SaveAsync(id, input);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await appointments.DeleteAsync(id, OwnerId);
        if (result.NotFound)
            return NotFound();
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Randevu kaydı silindi." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SaveAsync(int? id, BookingInput input)
    {
        if (ModelState.IsValid)
        {
            var result = id is int editId
                ? await appointments.UpdateAsync(editId, OwnerId, input)
                : await appointments.BookAsync(OwnerId, input);
            if (result.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = id.HasValue
                    ? "Randevu güncellendi ve yeniden onaya gönderildi."
                    : "Randevu talebiniz alındı. Hekim onayladığında durumu \"Onaylandı\" olarak görünür.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        var date = input.StartTime is { } s ? DateOnly.FromDateTime(s) : (DateOnly?)null;
        if (id.HasValue && await appointments.FindOwnedAsync(id.Value, OwnerId) is null)
            return NotFound();
        return View("Book", await BuildAsync(input.PetId, input.ServiceId, input.VeterinarianId, date, input, id));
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
    private async Task<BookingViewModel> BuildAsync(int? petId, int? serviceId, int? vetId, DateOnly? date, BookingInput input, int? editId = null)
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
                slots = await appointments.GetSlotsAsync(vet.Id, service.Id, d, excludingId: editId);
        }
        else
        {
            date = null;
        }

        return new BookingViewModel
        {
            EditId = editId,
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
