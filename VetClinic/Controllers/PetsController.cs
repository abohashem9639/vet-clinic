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
/// Üyenin kendi hayvanları ve aşı kayıtları. Sahip kimliği her zaman oturumdan alınır (formdan asla);
/// başka üyenin kaydına giden her istek 404 döner (IDOR koruması, bkz. PetManager).
/// </summary>
[Authorize(Roles = Roles.Member)]
public class PetsController(IPetManager pets, UserManager<ApplicationUser> users) : Controller
{
    private string OwnerId => users.GetUserId(User)!;

    public async Task<IActionResult> Index() => View(await pets.ListAsync(OwnerId));

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Photo(int id)
    {
        var content = await pets.GetPhotoAsync(id, OwnerId);
        return content is null ? NotFound() : File(content, "image/jpeg");
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await pets.FindAsync(id, OwnerId);
        if (pet is null)
            return NotFound();

        return View(new PetDetailsViewModel(pet, new VaccinationInput { DateGiven = DateOnly.FromDateTime(DateTime.Today) }));
    }

    [HttpGet]
    public IActionResult Create() => View(new PetInput());

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(PetPhotoProcessor.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Create(PetInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await pets.CreateAsync(OwnerId, input);
            if (result.Succeeded)
            {
                TempData["Success"] = $"{input.Name.Trim()} eklendi. Aşı kayıtlarını bu sayfadan girebilirsiniz.";
                return RedirectToAction(nameof(Details), new { id = result.Value });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await pets.FindAsync(id, OwnerId);
        if (pet is null)
            return NotFound();

        ViewBag.Id = id;
        ViewBag.HasPhoto = pet.Photo is not null;
        return View(new PetInput
        {
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(PetPhotoProcessor.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, PetInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await pets.UpdateAsync(id, OwnerId, input);
            if (result.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = "Bilgiler güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        ViewBag.Id = id;
        ViewBag.HasPhoto = await pets.GetPhotoAsync(id, OwnerId) is not null;
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await pets.FindAsync(id, OwnerId);
        return pet is null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await pets.DeleteAsync(id, OwnerId);
        if (result.NotFound)
            return NotFound();

        if (result.Succeeded)
        {
            TempData["Success"] = "Hayvan ve aşı kayıtları silindi.";
            return RedirectToAction(nameof(Index));
        }
        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- aşı kayıtları ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVaccine(int id, [Bind(Prefix = nameof(PetDetailsViewModel.NewVaccine))] VaccinationInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await pets.AddVaccinationAsync(id, OwnerId, input);
            if (result.NotFound)
                return NotFound();
            if (result.Succeeded)
            {
                TempData["Success"] = $"{input.VaccineName.Trim()} aşısı kaydedildi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }

        var pet = await pets.FindAsync(id, OwnerId);
        if (pet is null)
            return NotFound();
        return View(nameof(Details), new PetDetailsViewModel(pet, input));
    }

    [HttpGet]
    public async Task<IActionResult> EditVaccine(int id)
    {
        var record = await pets.FindVaccinationAsync(id, OwnerId);
        if (record is null)
            return NotFound();

        ViewBag.Record = record;
        return View(new VaccinationInput
        {
            VaccineName = record.VaccineName,
            DateGiven = record.DateGiven,
            NextDoseDate = record.NextDoseDate,
            Notes = record.Notes
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditVaccine(int id, VaccinationInput input)
    {
        var record = await pets.FindVaccinationAsync(id, OwnerId);
        if (record is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var result = await pets.UpdateVaccinationAsync(id, OwnerId, input);
            if (result.Succeeded)
            {
                TempData["Success"] = "Aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Details), new { id = record.PetId });
            }
            ModelState.AddModelError(string.Empty, result.Error!);
        }
        ViewBag.Record = record;
        return View(input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVaccine(int id)
    {
        var result = await pets.DeleteVaccinationAsync(id, OwnerId);
        if (result.NotFound)
            return NotFound();

        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Details), new { id = result.Value });
    }
}
