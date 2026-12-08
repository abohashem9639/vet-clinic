using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers;

/// <summary>
/// Veteriner hekim CRUD işlemleri. Hesap + profil oluşturma kuralları IVeterinarianManager içindedir.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class VeterinariansController(
    IVeterinarianManager vets,
    ISpecialtyManager specialties,
    IServiceManager services,
    IScheduleManager schedule) : Controller
{
    public async Task<IActionResult> Index() => View(await vets.GetAllAsync());

    public async Task<IActionResult> Details(int id)
    {
        var vet = await vets.GetByIdAsync(id);
        if (vet is null)
            return NotFound();

        ViewBag.AppointmentCount = await vets.CountAppointmentsAsync(id);
        ViewBag.Week = await schedule.GetWeekAsync(id);
        return View(vet);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadChoicesAsync();
        return View(new VeterinarianInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Password))
            ModelState.AddModelError(nameof(VeterinarianInput.Password), "Yeni hekim için şifre zorunludur.");

        if (ModelState.IsValid)
        {
            var result = await vets.CreateAsync(input);
            if (result.Succeeded)
            {
                TempData["Success"] = $"{input.FirstName.Trim()} {input.LastName.Trim()} hekim olarak eklendi. Bu e-posta ve şifreyle giriş yapabilir.";
                return RedirectToAction(nameof(Details), new { id = result.Value });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await LoadChoicesAsync();
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await vets.GetByIdAsync(id);
        if (vet is null)
            return NotFound();

        await LoadChoicesAsync();
        ViewBag.Id = id;
        return View(new VeterinarianInput
        {
            FirstName = vet.User.FirstName,
            LastName = vet.User.LastName,
            Email = vet.User.Email ?? "",
            Title = vet.Title,
            Phone = vet.Phone,
            Biography = vet.Biography,
            IsActive = vet.IsActive,
            SpecialtyIds = vet.Specialties.Select(s => s.Id).ToList(),
            ServiceIds = vet.Services.Select(s => s.Id).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await vets.UpdateAsync(id, input);
            if (result.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Hekim bilgileri güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await LoadChoicesAsync();
        ViewBag.Id = id;
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await vets.GetByIdAsync(id);
        if (vet is null)
            return NotFound();

        ViewBag.AppointmentCount = await vets.CountAppointmentsAsync(id);
        return View(vet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await vets.DeleteAsync(id);
        if (result.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Hekim ve giriş hesabı silindi.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Hours(int id)
    {
        var vet = await vets.GetByIdAsync(id);
        var week = await schedule.GetWeekAsync(id);
        if (vet is null || week is null)
            return NotFound();

        ViewBag.Vet = vet;
        return View(week);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hours(int id, ScheduleInput input)
    {
        var result = await schedule.SaveWeekAsync(id, input);
        if (result.NotFound)
            return NotFound();
        if (result.Succeeded)
        {
            TempData["Success"] = "Çalışma saatleri kaydedildi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Hata varsa form, kullanıcının girdiği değerlerle yeniden gösterilir.
        ModelState.AddModelError(string.Empty, result.Error!);
        ViewBag.Vet = await vets.GetByIdAsync(id);
        var week = (await schedule.GetWeekAsync(id))!.Select(d =>
        {
            var posted = input.Days.FirstOrDefault(p => p.Day == d.Day);
            return d with
            {
                Works = posted?.Works ?? false,
                Start = posted?.Start ?? d.ClinicOpen,
                End = posted?.End ?? d.ClinicClose
            };
        }).ToList();
        return View(week);
    }

    /// <summary>Formdaki uzmanlık ve hizmet onay kutuları için seçenekler.</summary>
    private async Task LoadChoicesAsync()
    {
        ViewBag.Specialties = await specialties.GetAllAsync();
        ViewBag.Services = await services.GetAllAsync();
    }
}
