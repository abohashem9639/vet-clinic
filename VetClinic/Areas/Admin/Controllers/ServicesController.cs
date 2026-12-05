using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers;

/// <summary>
/// Hizmet CRUD işlemleri. Controller yalnızca HTTP ile ilgilenir; kurallar IServiceManager içindedir.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ServicesController(IServiceManager services) : Controller
{
    /// <param name="durum">"aktif", "pasif" ya da boş (tümü)</param>
    public async Task<IActionResult> Index(string? durum)
    {
        var all = await services.GetAllAsync();
        ViewBag.Filter = durum is "aktif" or "pasif" ? durum : null;
        ViewBag.ActiveCount = all.Count(s => s.IsActive);
        ViewBag.TotalCount = all.Count;

        var shown = durum switch
        {
            "aktif" => all.Where(s => s.IsActive).ToList(),
            "pasif" => all.Where(s => !s.IsActive).ToList(),
            _ => all
        };
        return View(shown);
    }

    public async Task<IActionResult> Details(int id)
    {
        var service = await services.GetByIdAsync(id);
        if (service is null)
            return NotFound();

        ViewBag.AppointmentCount = await services.CountAppointmentsAsync(id);
        return View(service);
    }

    [HttpGet]
    public IActionResult Create() => View(new ServiceInput());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var result = await services.CreateAsync(input);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(ServiceInput.Name), result.Error!);
            return View(input);
        }

        TempData["Success"] = $"\"{input.Name.Trim()}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await services.GetByIdAsync(id);
        if (service is null)
            return NotFound();

        ViewBag.Id = id;
        return View(new ServiceInput
        {
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            IsActive = service.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceInput input)
    {
        ViewBag.Id = id;
        if (!ModelState.IsValid)
            return View(input);

        var result = await services.UpdateAsync(id, input);
        if (result.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(ServiceInput.Name), result.Error!);
            return View(input);
        }

        TempData["Success"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await services.GetByIdAsync(id);
        if (service is null)
            return NotFound();

        ViewBag.AppointmentCount = await services.CountAppointmentsAsync(id);
        return View(service);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await services.DeleteAsync(id);
        if (result.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Hizmet silindi.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}
